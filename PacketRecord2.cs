using System;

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

        // UI helper to show flag (if you provide PNGs, replace with image-binding)
        public string CountryIso { get; set; } = ""; // e.g. "US"

        public string DisplayIpWithFlag
        {
            get
            {
                // Quick emoji fallback for flags
                if (!string.IsNullOrEmpty(CountryIso) && CountryIso.Length == 2)
                {
                    try
                    {
                        // Convert country code to regional indicator symbols for emoji
                        var cc = CountryIso.ToUpperInvariant();
                        var chars = new System.Text.StringBuilder();
                        foreach (var c in cc)
                        {
                            chars.Append(char.ConvertFromUtf32(0x1F1E6 + (c - 'A')));
                        }
                        return $"{DestinationIp} {chars}";
                    }
                    catch { }
                }

                return DestinationIp;
            }
        }
    }
}