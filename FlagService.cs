using System;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace NetAnalyzer.Services
{
    public static class FlagService
    {
        // Application folder relative path where you will put PNGs (e.g. Assets/Flags/us.png)
        public static string FlagsFolder => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Flags");

        public static ImageSource? GetFlagImageForIso(string iso)
        {
            if (string.IsNullOrWhiteSpace(iso)) return null;
            try
            {
                var fileName = iso.ToLowerInvariant() + ".png";
                var filePath = Path.Combine(FlagsFolder, fileName);
                if (File.Exists(filePath))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.UriSource = new Uri(filePath, UriKind.Absolute);
                    bmp.DecodePixelHeight = 18;
                    bmp.EndInit();
                    bmp.Freeze();
                    return bmp;
                }
            }
            catch
            {
                // ignore, fallback to emoji handled by model
            }
            return null;
        }
    }
}