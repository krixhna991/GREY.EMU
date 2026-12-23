using System;
using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;

namespace GreyEmu
{
    public static class UpdateChecker
    {
        public const string CurrentVersion = "2.0.0";
        private const string LatestReleaseApi = "https://api.github.com/repos/krixhna991/GREY.EMU/releases/latest";

        public static async Task EnforceLatestVersionAsync()
        {
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd("GreyEmu-Updater/2.0");

                string json = await http.GetStringAsync(LatestReleaseApi);
                using var doc = JsonDocument.Parse(json);

                string tag = doc.RootElement.GetProperty("tag_name").GetString() ?? "";
                string releaseUrl = doc.RootElement.GetProperty("html_url").GetString()
                    ?? "https://github.com/krixhna991/GREY.EMU/releases/latest";

                string cleanLatest = tag.TrimStart('v', 'V');

                if (Version.TryParse(cleanLatest, out var latestVer) &&
                    Version.TryParse(CurrentVersion, out var currentVer) &&
                    latestVer > currentVer)
                {
                    var result = MessageBox.Show(
                        $"GREY.EMU {tag} is available!\n\nWould you like to open the download page now? (You can also continue using this version.)",
                        "Update Available - GREY.EMU",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Information);

                    if (result == MessageBoxResult.Yes)
                    {
                        Process.Start(new ProcessStartInfo(releaseUrl) { UseShellExecute = true });
                    }
                }
            }
            catch
            {
                // Offline or API error — silently continue launching
            }
        }
    }
}