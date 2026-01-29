using PacketDotNet;
using SharpPcap;
using System;
using System.Net;
using System.Threading.Tasks;
using NetAnalyzer.Models;
using MaxMind.Db; // optional

namespace NetAnalyzer.Services
{
    public class CaptureService
    {
        private ICaptureDevice? _device;
        private bool _running;
        private readonly Data.LabelRepository _labels;
        private readonly string? _geoDbPath;
        private readonly Reader? _mmdb;

        public event EventHandler<PacketRecord>? PacketCaptured;

        public CaptureService(Data.LabelRepository labels, string? geoDbPath = null)
        {
            _labels = labels;
            _geoDbPath = geoDbPath;
            if (!string.IsNullOrEmpty(_geoDbPath))
            {
                try
                {
                    _mmdb = new Reader(_geoDbPath);
                }
                catch
                {
                    _mmdb = null;
                }
            }
        }

        public async Task StartCaptureAsync()
        {
            if (_running) return;

            // Select first device for prototype; later present UI to choose
            var devices = CaptureDeviceList.Instance;
            if (devices.Count < 1) throw new InvalidOperationException("No capture devices found. Install Npcap or run as admin.");

            _device = devices[0];
            _device.OnPacketArrival += Device_OnPacketArrival;
            _device.Open(DeviceMode.Promiscuous, 1000);
            _device.StartCapture();
            _running = true;
            await Task.CompletedTask;
        }

        public void StopCapture()
        {
            if (!_running || _device == null) return;

            _device.StopCapture();
            _device.OnPacketArrival -= Device_OnPacketArrival;
            _device.Close();
            _device = null;
            _running = false;
        }

        private async void Device_OnPacketArrival(object? sender, PacketCapture e)
        {
            try
            {
                var raw = PacketDotNet.Packet.ParsePacket(e.GetPacket().LinkLayerType, e.GetPacket().Data);
                var ipPacket = raw.Extract<IpPacket>();
                if (ipPacket == null) return;

                var transport = raw.Extract<TcpPacket>() as TransportPacket ?? raw.Extract<UdpPacket>() as TransportPacket;

                var destIp = ipPacket.DestinationAddress.ToString();
                int? destPort = transport?.DestinationPort;
                var timestamp = e.Header.Timestamp;

                var hostname = "";
                try { var entry = await Dns.GetHostEntryAsync(destIp); hostname = entry.HostName; } catch { hostname = ""; }

                // GeoIP lookup if available
                string location = "";
                string countryIso = "";
                try
                {
                    if (_mmdb != null)
                    {
                        var res = _mmdb.Find<DynamicObject>(ipPacket.DestinationAddress.ToString());
                        if (res != null)
                        {
                            // attempt to read country / city
                            if (res.TryGetValue("country", out var countryObj) && countryObj is System.Text.Json.JsonElement ce &&
                                ce.TryGetProperty("iso_code", out var isoEl))
                            {
                                countryIso = isoEl.GetString() ?? "";
                            }
                            if (res.TryGetValue("city", out var cityObj) && cityObj is System.Text.Json.JsonElement cityEl &&
                                cityEl.TryGetProperty("names", out var names))
                            {
                                if (names.TryGetProperty("en", out var n)) location = n.GetString() ?? "";
                            }
                        }
                    }
                }
                catch { /* ignore geo errors */ }

                var label = await _labels.GetLabelForIpAsync(destIp) ?? "";

                var rec = new PacketRecord
                {
                    DestinationIp = destIp,
                    DestinationPort = destPort,
                    Hostname = hostname,
                    Location = string.IsNullOrEmpty(location) ? countryIso : $"{countryIso} {location}",
                    Label = label,
                    Timestamp = timestamp.Date
                };
                rec.CountryIso = countryIso;

                PacketCaptured?.Invoke(this, rec);
            }
            catch
            {
                // swallow prototype exceptions
            }
        }
    }
}