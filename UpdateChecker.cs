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
        // Har naye release par is version ko badhana (e.g., "1.0.1" -> "1.0.2")
        public const string CurrentVersion = "1.0.1";
        private const string LatestReleaseApi = "https://api.github.com/repos/krixhna991/GREY.EMU/releases/latest";

        public static async Task EnforceLatestVersionAsync()
        {
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd("GreyEmu-Updater/1.0");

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
                        $"GREY.EMU ka naya update ({tag}) available hai!\n\nAage chalane ke liye update karna zaroori hai. Kya abhi download karna hai?",
                        "Update Required - GREY.EMU",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (result == MessageBoxResult.Yes)
                    {
                        Process.Start(new ProcessStartInfo(releaseUrl) { UseShellExecute = true });
                    }

                    Application.Current.Shutdown();
                }
            }
            catch
            {
                // Internet off hone par app crash nahi hoga
            }
        }
    }
}