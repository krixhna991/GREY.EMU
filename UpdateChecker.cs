using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;

namespace GreyEmu
{
    public enum UpdateStatus
    {
        UpToDate,
        UpdateAvailable,
        Error
    }

    public sealed record UpdateCheckResult(
        UpdateStatus Status,
        string CurrentVersion,
        string? LatestTag = null,
        string? ReleaseUrl = null,
        string? ErrorMessage = null);

    public static class UpdateChecker
    {
        public const string CurrentVersion = "2.0.0";
        private const string LatestReleaseApi = "https://api.github.com/repos/krixhna991/GREY.EMU/releases/latest";
        private const string FallbackReleaseUrl = "https://github.com/krixhna991/GREY.EMU/releases/latest";

        public static async Task<UpdateCheckResult> CheckForUpdatesAsync()
        {
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd($"GreyEmu-Updater/{CurrentVersion}");

                using var resp = await http.GetAsync(LatestReleaseApi);
                if (resp.StatusCode == HttpStatusCode.NotFound)
                    return new UpdateCheckResult(UpdateStatus.UpToDate, CurrentVersion, $"v{CurrentVersion}", FallbackReleaseUrl);

                if (!resp.IsSuccessStatusCode)
                    return new UpdateCheckResult(UpdateStatus.Error, CurrentVersion, ErrorMessage: $"GitHub HTTP {(int)resp.StatusCode}");

                string json = await resp.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);

                string tag = doc.RootElement.TryGetProperty("tag_name", out var tagProp)
                    ? (tagProp.GetString() ?? string.Empty)
                    : string.Empty;

                string releaseUrl = doc.RootElement.TryGetProperty("html_url", out var urlProp)
                    ? (urlProp.GetString() ?? FallbackReleaseUrl)
                    : FallbackReleaseUrl;

                string cleanLatest = tag.Trim().TrimStart('v', 'V').Split('-')[0];

                if (Version.TryParse(cleanLatest, out var latestVer) &&
                    Version.TryParse(CurrentVersion, out var currentVer) &&
                    latestVer > currentVer)
                {
                    return new UpdateCheckResult(UpdateStatus.UpdateAvailable, CurrentVersion, tag, releaseUrl);
                }

                return new UpdateCheckResult(UpdateStatus.UpToDate, CurrentVersion, string.IsNullOrWhiteSpace(tag) ? $"v{CurrentVersion}" : tag, releaseUrl);
            }
            catch (TaskCanceledException)
            {
                return new UpdateCheckResult(UpdateStatus.Error, CurrentVersion, ErrorMessage: "Connection timed out");
            }
            catch
            {
                return new UpdateCheckResult(UpdateStatus.Error, CurrentVersion, ErrorMessage: "No internet connection");
            }
        }

        public static void PromptAndOpenUpdate(UpdateCheckResult result)
        {
            if (result.Status != UpdateStatus.UpdateAvailable) return;

            string tag = string.IsNullOrWhiteSpace(result.LatestTag) ? "New Release" : result.LatestTag;
            string url = string.IsNullOrWhiteSpace(result.ReleaseUrl) ? FallbackReleaseUrl : result.ReleaseUrl;

            var choice = MessageBox.Show(
                $"GREY.EMU {tag} is available! (Current: v{result.CurrentVersion})\n\nOpen the GitHub download page now?",
                "Update Available - GREY.EMU",
                MessageBoxButton.YesNo,
                MessageBoxImage.Information);

            if (choice == MessageBoxResult.Yes)
            {
                try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
            }
        }

        // Startup silent check (optional prompt only if newer release exists)
        public static async Task EnforceLatestVersionAsync()
        {
            var result = await CheckForUpdatesAsync();
            if (result.Status == UpdateStatus.UpdateAvailable)
                PromptAndOpenUpdate(result);
        }
    }
}