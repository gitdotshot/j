using System;
using System.Windows.Media;

namespace NetAnalyzer.Models
{
    public class PacketRecord
    {
        public string DestinationIp { get; set; } = "";
        public int? DestinationPort { get; set; }
        public string Location { get; set; } = "";
        public string Hostname { get; set; } = "";
        public string Label { get; set; } = "";
        public DateTime Timestamp { get; set; }

        public string CountryIso { get; set; } = ""; // e.g. "US"

        // UI helpers
        public string DisplayIp => DestinationIp;

        // Emoji fallback if no image available
        public string DisplayIpWithEmojiFlag
        {
            get
            {
                if (!string.IsNullOrEmpty(CountryIso) && CountryIso.Length == 2)
                {
                    try
                    {
                        var cc = CountryIso.ToUpperInvariant();
                        var sb = new System.Text.StringBuilder();
                        foreach (var c in cc) sb.Append(char.ConvertFromUtf32(0x1F1E6 + (c - 'A')));
                        return $"{DestinationIp} {sb}";
                    }
                    catch { }
                }
                return DestinationIp;
            }
        }

        // Will be set at time of creation by CaptureService
        public ImageSource? FlagImage { get; set; }
    }
}