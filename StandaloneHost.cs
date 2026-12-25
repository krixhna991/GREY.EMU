using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32.SafeHandles;

namespace GreyEmu
{
    /// <summary>
    /// Unified borderless GPU docking host + resilient IPv4-first resumable downloader
    /// for all standalone engines: xemu, Xenia Canary, PCSX2, PPSSPP, Dolphin, RMG, Flycast, Azahar, Ruffle, EKA2L1, Android.
    /// </summary>
    public sealed class StandaloneHost : IDisposable
    {
        public static readonly string[] GpuRenderers = { "Auto", "D3D12", "Vulkan" };

        private const string BrowserUserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
        private const string SevenZipStandaloneUrl = "https://www.7-zip.org/a/7zr.exe";

        private static readonly HttpClient _fastDlHttp = CreateFastDownloadClient();

        private const int GWL_STYLE = -16, GWL_EXSTYLE = -20, GWLP_HWNDPARENT = -8;
        private const long WS_CAPTION = 0x00C00000L, WS_THICKFRAME = 0x00040000L, WS_MINIMIZEBOX = 0x00020000L;
        private const long WS_MAXIMIZEBOX = 0x00010000L, WS_SYSMENU = 0x00080000L, WS_BORDER = 0x00800000L;
        private const long WS_DLGFRAME = 0x00400000L, WS_POPUP = 0x80000000L;
        private const long WS_EX_APPWINDOW = 0x00040000L, WS_EX_TOOLWINDOW = 0x00000080L, WS_EX_WINDOWEDGE = 0x00000100L;
        private const long WS_EX_CLIENTEDGE = 0x00000200L, WS_EX_DLGMODALFRAME = 0x00000001L, WS_EX_STATICEDGE = 0x00020000L;
        private const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOZORDER = 0x0004, SWP_NOACTIVATE = 0x0010, SWP_FRAMECHANGED = 0x0020, SWP_SHOWWINDOW = 0x0040, SWP_ASYNCWINDOWPOS = 0x4000;
        private const int SW_HIDE = 0, SW_SHOW = 5, SW_SHOWNA = 8;
        private const int SRCCOPY = 0x00CC0020;

        private static readonly IntPtr HWND_TOP = IntPtr.Zero;
        private static readonly IntPtr HWND_BOTTOM = new IntPtr(1);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }
        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
        [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
        [DllImport("user32.dll")] private static extern IntPtr GetWindowLongPtrW(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")] private static extern IntPtr SetWindowLongPtrW(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
        [DllImport("user32.dll")] private static extern IntPtr GetMenu(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool SetMenu(IntPtr hWnd, IntPtr hMenu);
        [DllImport("user32.dll")] private static extern bool DrawMenuBar(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] private static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool bRedraw);
        [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);
        [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);
        [DllImport("gdi32.dll")] private static extern bool BitBlt(IntPtr hdcDest, int nXDest, int nYDest, int nWidth, int nHeight, IntPtr hdcSrc, int nXSrc, int nYSrc, int dwRop);
        [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr hObject);

        private readonly Window _owner;
        private FrameworkElement _viewport;
        private readonly Func<bool> _shouldHide;
        private readonly DispatcherTimer _syncTimer;

        private Process? _process;
        private IntPtr _hwnd = IntPtr.Zero;
        private uint _trackedPid;
        private bool _hidden;
        private volatile bool _isActive;
        private volatile bool _androidBooting;
        private volatile bool _androidBootCompleted;
        private string _activeRuntimeRoot = string.Empty;
        private string? _activeAndroidPkg;
        private CancellationTokenSource? _androidCts;
        private int _launchToken;
        private float _volume = 0.85f;
        private bool _muted;

        public event Action? Exited;
        public event Action<string>? StatusChanged;
        public bool IsRunning => _isActive;
        public string ActiveCoreId { get; private set; } = string.Empty;

        public void SetViewport(FrameworkElement viewport) => _viewport = viewport;

        public StandaloneHost(Window owner, FrameworkElement viewport, Func<bool> shouldHide)
        {
            _owner = owner;
            _viewport = viewport;
            _shouldHide = shouldHide;

            _syncTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
            _syncTimer.Tick += (_, _) => OnSyncTick();
        }

        private static HttpClient CreateFastDownloadClient()
        {
            var handler = new SocketsHttpHandler
            {
                MaxConnectionsPerServer = 8,
                PooledConnectionLifetime = TimeSpan.FromMinutes(2),
                ConnectTimeout = TimeSpan.FromSeconds(12),
                AutomaticDecompression = DecompressionMethods.None,
                ConnectCallback = async (context, ct) =>
                {
                    var addrs = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, ct);
                    var ordered = addrs
                        .OrderBy(a => a.AddressFamily == AddressFamily.InterNetwork ? 0 : 1)
                        .ToArray();

                    Exception? lastEx = null;
                    foreach (var ip in ordered)
                    {
                        var sock = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                        try
                        {
                            await sock.ConnectAsync(ip, context.DnsEndPoint.Port, ct);
                            return new NetworkStream(sock, ownsSocket: true);
                        }
                        catch (Exception ex)
                        {
                            sock.Dispose();
                            lastEx = ex;
                        }
                    }
                    throw lastEx ?? new SocketException();
                }
            };
            var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("GreyEmu/2.0");
            return client;
        }

        // ================= ENGINE PATHS & INSTALL DETECTION =================

        public static string GetEngineDir(string runtimeRootDir, string coreId) => coreId.ToLowerInvariant() switch
        {
            "xemu_standalone" => Path.Combine(runtimeRootDir, "xemu"),
            "xenia_standalone" => Path.Combine(runtimeRootDir, "xenia"),
            "pcsx2_standalone" => Path.Combine(runtimeRootDir, "pcsx2"),
            "ppsspp_standalone" => Path.Combine(runtimeRootDir, "ppsspp"),
            "dolphin_standalone" => Path.Combine(runtimeRootDir, "dolphin"),
            "rmg_standalone" => Path.Combine(runtimeRootDir, "rmg"),
            "flycast_standalone" => Path.Combine(runtimeRootDir, "flycast"),
            "azahar_standalone" => Path.Combine(runtimeRootDir, "azahar"),
            "ruffle_standalone" => Path.Combine(runtimeRootDir, "ruffle"),
            "eka2l1_standalone" => Path.Combine(runtimeRootDir, "eka2l1"),
            "android_standalone" => Path.Combine(runtimeRootDir, "android"),
            _ => Path.Combine(runtimeRootDir, coreId)
        };

        public static string? FindEngineExe(string runtimeRootDir, string coreId)
        {
            if (coreId.Equals("android_standalone", StringComparison.OrdinalIgnoreCase))
            {
                string emu = AndroidHost.GetEmulatorExePath(runtimeRootDir);
                string adb = AndroidHost.GetAdbPath(runtimeRootDir);
                string avd = AndroidHost.GetAvdDir(runtimeRootDir);
                return (File.Exists(emu) && File.Exists(adb) && Directory.Exists(avd)) ? emu : null;
            }

            string dir = GetEngineDir(runtimeRootDir, coreId);
            if (!Directory.Exists(dir)) return null;

            string[] patterns = coreId.ToLowerInvariant() switch
            {
                "xemu_standalone" => new[] { "xemu.exe" },
                "xenia_standalone" => new[] { "xenia_canary.exe", "xenia*.exe" },
                "pcsx2_standalone" => new[] { "pcsx2-qt.exe", "pcsx2*.exe" },
                "ppsspp_standalone" => new[] { "PPSSPPWindows64.exe", "PPSSPPWindows.exe", "ppsspp*.exe" },
                "dolphin_standalone" => new[] { "Dolphin.exe" },
                "rmg_standalone" => new[] { "RMG.exe" },
                "flycast_standalone" => new[] { "flycast.exe" },
                "azahar_standalone" => new[] { "azahar.exe", "azahar-qt.exe", "citra-qt.exe", "azahar*.exe" },
                "ruffle_standalone" => new[] { "ruffle.exe", "ruffle*.exe" },
                "eka2l1_standalone" => new[] { "eka2l1_qt.exe", "eka2l1*.exe" },
                _ => new[] { "*.exe" }
            };

            try
            {
                foreach (string pattern in patterns)
                {
                    var match = Directory.EnumerateFiles(dir, pattern, SearchOption.AllDirectories)
                        .FirstOrDefault(f =>
                        {
                            string fn = Path.GetFileName(f);
                            return !fn.Contains("unins", StringComparison.OrdinalIgnoreCase) &&
                                   !fn.Contains("updater", StringComparison.OrdinalIgnoreCase) &&
                                   !fn.Contains("crash", StringComparison.OrdinalIgnoreCase) &&
                                   !fn.Contains("room", StringComparison.OrdinalIgnoreCase) &&
                                   !fn.Contains("test", StringComparison.OrdinalIgnoreCase);
                        });
                    if (!string.IsNullOrEmpty(match)) return match;
                }
            }
            catch { }
            return null;
        }

        public static bool IsInstalled(string runtimeRootDir, string coreId) => FindEngineExe(runtimeRootDir, coreId) != null;

        public static void DeleteEngine(string runtimeRootDir, string coreId)
        {
            string dir = GetEngineDir(runtimeRootDir, coreId);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        // ================= RESILIENT RESUMABLE DOWNLOADER =================

        private sealed class RangeNotSupportedException : Exception { }

        private static string FormatSpeed(double bytesPerSec)
        {
            if (bytesPerSec >= 1024 * 1024) return $"{bytesPerSec / (1024 * 1024):0.0} MB/s";
            return $"{Math.Max(1, bytesPerSec / 1024):0} KB/s";
        }

        private static string GetPartCachePath(string url)
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(url));
            string tag = Convert.ToHexString(hash)[..12].ToLowerInvariant();
            return Path.Combine(Path.GetTempPath(), $"greyemu_dl_{tag}.part");
        }

        private static bool ShouldAvoidParallelChunks(string url) =>
            url.Contains("dolphin-emu.org", StringComparison.OrdinalIgnoreCase);

        public static async Task<bool> DownloadFileWithProgressAsync(
            HttpClient http,
            string url,
            string destinationPath,
            Action<string> onStatus,
            Action<double?>? onProgress,
            string statusPrefix = "Downloading",
            bool useBrowserUserAgent = false)
        {
            if (ShouldAvoidParallelChunks(url))
                return await DownloadResumableStreamAsync(url, destinationPath, onStatus, onProgress, statusPrefix, useBrowserUserAgent);

            try
            {
                if (await TryParallelDownloadAsync(url, destinationPath, onStatus, onProgress, statusPrefix, useBrowserUserAgent))
                    return true;
            }
            catch
            {
                try { if (File.Exists(destinationPath)) File.Delete(destinationPath); } catch { }
            }

            return await DownloadResumableStreamAsync(url, destinationPath, onStatus, onProgress, statusPrefix, useBrowserUserAgent);
        }

        private static async Task<bool> TryParallelDownloadAsync(
            string url,
            string destinationPath,
            Action<string> onStatus,
            Action<double?>? onProgress,
            string statusPrefix,
            bool useBrowserUserAgent)
        {
            string resolvedUrl = url;
            long totalBytes;

            using (var headCts = new CancellationTokenSource(TimeSpan.FromSeconds(12)))
            using (var headReq = new HttpRequestMessage(HttpMethod.Head, url))
            {
                if (useBrowserUserAgent) headReq.Headers.UserAgent.ParseAdd(BrowserUserAgent);
                using var headResp = await _fastDlHttp.SendAsync(headReq, HttpCompletionOption.ResponseHeadersRead, headCts.Token);
                if (!headResp.IsSuccessStatusCode) return false;

                bool acceptsRanges = headResp.Headers.AcceptRanges.Any(r => r.Equals("bytes", StringComparison.OrdinalIgnoreCase));
                if (!acceptsRanges || headResp.Content.Headers.ContentLength is not long len || len < 3L * 1024 * 1024)
                    return false;

                totalBytes = len;
                resolvedUrl = headResp.RequestMessage?.RequestUri?.ToString() ?? url;
            }

            const int parts = 4;
            long chunkSize = (totalBytes + parts - 1) / parts;
            long totalReceived = 0;
            long lastSpeedBytes = 0;
            double currentSpeedBps = 0;
            double maxReportedPct = 0;
            var uiLock = new object();
            var uiSw = Stopwatch.StartNew();
            var speedSw = Stopwatch.StartNew();
            using var abortCts = new CancellationTokenSource();

            onProgress?.Invoke(0);
            onStatus($"{statusPrefix} 0%");

            void ReportProgress(int addedBytes, bool force = false)
            {
                long received = Interlocked.Add(ref totalReceived, addedBytes);
                lock (uiLock)
                {
                    if (!force && uiSw.ElapsedMilliseconds < 120) return;
                    uiSw.Restart();

                    if (speedSw.ElapsedMilliseconds >= 450)
                    {
                        double secs = speedSw.Elapsed.TotalSeconds;
                        long delta = received - lastSpeedBytes;
                        currentSpeedBps = secs > 0 ? delta / secs : 0;
                        lastSpeedBytes = received;
                        speedSw.Restart();
                    }

                    double pct = Math.Clamp((double)received * 100.0 / totalBytes, 0.0, 100.0);
                    if (pct > maxReportedPct) maxReportedPct = pct;
                    int wholePct = (int)Math.Floor(maxReportedPct);
                    onProgress?.Invoke(maxReportedPct);
                    onStatus(currentSpeedBps > 0 ? $"{wholePct}% • {FormatSpeed(currentSpeedBps)}" : $"{statusPrefix} {wholePct}%");
                }
            }

            using SafeFileHandle handle = File.OpenHandle(
                destinationPath,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                FileOptions.Asynchronous,
                preallocationSize: totalBytes);

            var tasks = new List<Task>(parts);
            for (int i = 0; i < parts; i++)
            {
                long start = i * chunkSize;
                if (start >= totalBytes) break;
                long end = Math.Min(totalBytes - 1, start + chunkSize - 1);

                tasks.Add(Task.Run(async () =>
                {
                    long offset = start;
                    byte[] buffer = new byte[65536];

                    for (int attempt = 0; attempt < 5 && offset <= end; attempt++)
                    {
                        abortCts.Token.ThrowIfCancellationRequested();
                        try
                        {
                            using var req = new HttpRequestMessage(HttpMethod.Get, resolvedUrl);
                            if (useBrowserUserAgent) req.Headers.UserAgent.ParseAdd(BrowserUserAgent);
                            req.Headers.Range = new RangeHeaderValue(offset, end);

                            using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(abortCts.Token);
                            connectCts.CancelAfter(TimeSpan.FromSeconds(15));
                            using var resp = await _fastDlHttp.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, connectCts.Token);

                            if (resp.StatusCode == HttpStatusCode.OK)
                            {
                                abortCts.Cancel();
                                throw new RangeNotSupportedException();
                            }
                            if (resp.StatusCode != HttpStatusCode.PartialContent)
                                throw new HttpRequestException($"HTTP {(int)resp.StatusCode}");

                            await using var netStream = await resp.Content.ReadAsStreamAsync(abortCts.Token);
                            while (offset <= end)
                            {
                                int toRead = (int)Math.Min(buffer.Length, end - offset + 1);
                                using var readCts = CancellationTokenSource.CreateLinkedTokenSource(abortCts.Token);
                                readCts.CancelAfter(TimeSpan.FromSeconds(20));
                                int bytesRead = await netStream.ReadAsync(buffer.AsMemory(0, toRead), readCts.Token);
                                if (bytesRead <= 0) break;

                                await RandomAccess.WriteAsync(handle, buffer.AsMemory(0, bytesRead), offset, abortCts.Token);
                                offset += bytesRead;
                                ReportProgress(bytesRead);
                            }

                            if (offset > end) return;
                        }
                        catch (RangeNotSupportedException) { throw; }
                        catch when (attempt < 4 && !abortCts.IsCancellationRequested)
                        {
                            await Task.Delay(400 * (attempt + 1), abortCts.Token);
                        }
                    }

                    if (offset <= end)
                    {
                        abortCts.Cancel();
                        throw new IOException("Chunk incomplete.");
                    }
                }));
            }

            await Task.WhenAll(tasks);
            ReportProgress(0, force: true);
            onProgress?.Invoke(100);
            return totalReceived >= totalBytes;
        }

        private static async Task<bool> DownloadResumableStreamAsync(
            string url,
            string destinationPath,
            Action<string> onStatus,
            Action<double?>? onProgress,
            string statusPrefix,
            bool useBrowserUserAgent)
        {
            string partPath = GetPartCachePath(url);
            long expectedTotal = -1;
            long received = File.Exists(partPath) ? new FileInfo(partPath).Length : 0;

            try
            {
                using var headCts = new CancellationTokenSource(TimeSpan.FromSeconds(12));
                using var headReq = new HttpRequestMessage(HttpMethod.Head, url);
                if (useBrowserUserAgent) headReq.Headers.UserAgent.ParseAdd(BrowserUserAgent);
                using var headResp = await _fastDlHttp.SendAsync(headReq, HttpCompletionOption.ResponseHeadersRead, headCts.Token);
                if (headResp.IsSuccessStatusCode && headResp.Content.Headers.ContentLength is long len && len > 0)
                    expectedTotal = len;
            }
            catch { }

            if (expectedTotal > 0 && received == expectedTotal)
            {
                onProgress?.Invoke(100);
                onStatus($"{statusPrefix} 100%");
                File.Copy(partPath, destinationPath, overwrite: true);
                return true;
            }
            if (expectedTotal > 0 && received > expectedTotal)
            {
                try { File.Delete(partPath); } catch { }
                received = 0;
            }

            byte[] buffer = new byte[65536];
            const int maxResumes = 20;

            for (int attempt = 0; attempt < maxResumes; attempt++)
            {
                try
                {
                    using var req = new HttpRequestMessage(HttpMethod.Get, url);
                    if (useBrowserUserAgent) req.Headers.UserAgent.ParseAdd(BrowserUserAgent);
                    if (received > 0) req.Headers.Range = new RangeHeaderValue(received, null);

                    using var connectCts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
                    using var resp = await _fastDlHttp.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, connectCts.Token);

                    if (resp.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
                    {
                        if (expectedTotal > 0 && received >= expectedTotal)
                        {
                            File.Copy(partPath, destinationPath, overwrite: true);
                            onProgress?.Invoke(100);
                            return true;
                        }
                        try { File.Delete(partPath); } catch { }
                        received = 0;
                        continue;
                    }

                    if (!resp.IsSuccessStatusCode && resp.StatusCode != HttpStatusCode.PartialContent)
                    {
                        if ((int)resp.StatusCode is 429 or >= 500)
                        {
                            await Task.Delay(1500 * Math.Min(attempt + 1, 4));
                            continue;
                        }
                        return false;
                    }

                    bool isResume = resp.StatusCode == HttpStatusCode.PartialContent && received > 0;
                    if (!isResume)
                    {
                        received = 0;
                        if (resp.Content.Headers.ContentLength is long cl && cl > 0)
                            expectedTotal = cl;
                    }
                    else
                    {
                        if (resp.Content.Headers.ContentRange?.Length is long crLen && crLen > 0)
                            expectedTotal = crLen;
                        else if (expectedTotal <= 0 && resp.Content.Headers.ContentLength is long rem && rem > 0)
                            expectedTotal = received + rem;
                    }

                    if (expectedTotal > 0)
                    {
                        double startPct = Math.Clamp((double)received * 100.0 / expectedTotal, 0.0, 100.0);
                        onProgress?.Invoke(startPct);
                        onStatus($"{statusPrefix} {(int)Math.Floor(startPct)}%");
                    }
                    else
                    {
                        onProgress?.Invoke(null);
                        onStatus($"{statusPrefix}...");
                    }

                    await using (var netStream = await resp.Content.ReadAsStreamAsync())
                    await using (var fs = new FileStream(partPath, isResume ? FileMode.OpenOrCreate : FileMode.Create, FileAccess.Write, FileShare.None, 65536, useAsync: true))
                    {
                        if (isResume) fs.Seek(received, SeekOrigin.Begin);

                        long lastSpeedBytes = received;
                        double currentSpeedBps = 0;
                        var uiSw = Stopwatch.StartNew();
                        var speedSw = Stopwatch.StartNew();

                        while (true)
                        {
                            using var readCts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                            int bytesRead = await netStream.ReadAsync(buffer.AsMemory(0, buffer.Length), readCts.Token);
                            if (bytesRead <= 0) break;

                            await fs.WriteAsync(buffer.AsMemory(0, bytesRead));
                            received += bytesRead;

                            if (speedSw.ElapsedMilliseconds >= 500)
                            {
                                double secs = speedSw.Elapsed.TotalSeconds;
                                currentSpeedBps = secs > 0 ? (received - lastSpeedBytes) / secs : 0;
                                lastSpeedBytes = received;
                                speedSw.Restart();
                            }

                            if (uiSw.ElapsedMilliseconds >= 150)
                            {
                                uiSw.Restart();
                                if (expectedTotal > 0)
                                {
                                    double pct = Math.Clamp((double)received * 100.0 / expectedTotal, 0.0, 100.0);
                                    int wholePct = (int)Math.Floor(pct);
                                    onProgress?.Invoke(pct);
                                    onStatus(currentSpeedBps > 0 ? $"{wholePct}% • {FormatSpeed(currentSpeedBps)}" : $"{statusPrefix} {wholePct}%");
                                }
                                else
                                {
                                    double mb = received / (1024.0 * 1024.0);
                                    onProgress?.Invoke(null);
                                    onStatus(currentSpeedBps > 0 ? $"{mb:0.1} MB • {FormatSpeed(currentSpeedBps)}" : $"{statusPrefix} {mb:0.1} MB");
                                }
                            }
                        }

                        await fs.FlushAsync();
                    }

                    if (expectedTotal <= 0 || received >= expectedTotal)
                    {
                        onProgress?.Invoke(100);
                        File.Copy(partPath, destinationPath, overwrite: true);
                        try { File.Delete(partPath); } catch { }
                        return true;
                    }

                    int curPct = (int)Math.Floor(Math.Clamp((double)received * 100.0 / expectedTotal, 0.0, 100.0));
                    onStatus($"Resuming {curPct}%...");
                    await Task.Delay(800);
                }
                catch when (attempt < maxResumes - 1)
                {
                    if (expectedTotal > 0 && received > 0)
                    {
                        int curPct = (int)Math.Floor(Math.Clamp((double)received * 100.0 / expectedTotal, 0.0, 100.0));
                        onProgress?.Invoke(curPct);
                        onStatus($"Resuming {curPct}%...");
                    }
                    else
                    {
                        onStatus("Reconnecting...");
                    }
                    await Task.Delay(1000 * Math.Min(attempt + 1, 3));
                }
            }

            return false;
        }

        private static bool HasValidArchiveHeader(string path, bool isZip)
        {
            try
            {
                Span<byte> hdr = stackalloc byte[6];
                using var fs = File.OpenRead(path);
                if (fs.Read(hdr) < 6) return false;
                if (isZip) return hdr[0] == 0x50 && hdr[1] == 0x4B;
                return hdr[0] == 0x37 && hdr[1] == 0x7A && hdr[2] == 0xBC && hdr[3] == 0xAF && hdr[4] == 0x27 && hdr[5] == 0x1C;
            }
            catch { return false; }
        }

        // ================= 1-CLICK GITHUB / OFFICIAL DOWNLOADERS =================

        public static async Task<(bool Ok, string Status)> DownloadEngineAsync(
            HttpClient http, string runtimeRootDir, string coreId, Action<string> onStatus, Action<double?>? onProgress = null)
        {
            string targetDir = GetEngineDir(runtimeRootDir, coreId);

            if (coreId.Equals("android_standalone", StringComparison.OrdinalIgnoreCase))
            {
                return IsInstalled(runtimeRootDir, coreId)
                    ? (true, "Installed")
                    : await AndroidHost.InstallRuntimeAsync(http, runtimeRootDir, onStatus, onProgress);
            }

            if (coreId.Equals("dolphin_standalone", StringComparison.OrdinalIgnoreCase))
                return await DownloadDolphinAsync(http, runtimeRootDir, targetDir, onStatus, onProgress);

            if (coreId.Equals("pcsx2_standalone", StringComparison.OrdinalIgnoreCase))
                return await DownloadPcsx2Async(http, runtimeRootDir, targetDir, onStatus, onProgress);

            var (apis, predicate, label) = coreId.ToLowerInvariant() switch
            {
                "xemu_standalone" => (
                    new[] { "https://api.github.com/repos/xemu-project/xemu/releases?per_page=10" },
                    (Func<string, bool>)(n => n.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && n.Contains("win", StringComparison.OrdinalIgnoreCase) && !n.Contains("arm", StringComparison.OrdinalIgnoreCase) && !n.Contains("dbg", StringComparison.OrdinalIgnoreCase) && !n.Contains("pdb", StringComparison.OrdinalIgnoreCase)),
                    "xemu"),
                "xenia_standalone" => (
                    new[] { "https://api.github.com/repos/xenia-canary/xenia-canary-releases/releases?per_page=10", "https://api.github.com/repos/xenia-canary/xenia-canary/releases?per_page=10" },
                    (Func<string, bool>)(n => n.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && n.Contains("win", StringComparison.OrdinalIgnoreCase) && !n.Contains("pdb", StringComparison.OrdinalIgnoreCase)),
                    "Xenia"),
                "ppsspp_standalone" => (
                    new[] { "https://api.github.com/repos/hrydgard/ppsspp/releases?per_page=10" },
                    (Func<string, bool>)(n => n.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && n.Contains("win", StringComparison.OrdinalIgnoreCase) && !n.Contains("arm", StringComparison.OrdinalIgnoreCase) && !n.Contains("symbols", StringComparison.OrdinalIgnoreCase)),
                    "PPSSPP"),
                "rmg_standalone" => (
                    new[] { "https://api.github.com/repos/Rosalie241/RMG/releases?per_page=10" },
                    (Func<string, bool>)(n => n.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && n.Contains("win", StringComparison.OrdinalIgnoreCase) && !n.Contains("arm", StringComparison.OrdinalIgnoreCase)),
                    "RMG"),
                "flycast_standalone" => (
                    new[] { "https://api.github.com/repos/flyinghead/flycast/releases?per_page=10" },
                    (Func<string, bool>)(n => n.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && n.Contains("win64", StringComparison.OrdinalIgnoreCase)),
                    "Flycast"),
                "azahar_standalone" => (
                    new[] { "https://api.github.com/repos/azahar-emu/azahar/releases?per_page=10" },
                    (Func<string, bool>)(n =>
                        n.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) &&
                        n.Contains("windows", StringComparison.OrdinalIgnoreCase) &&
                        !n.Contains("libretro", StringComparison.OrdinalIgnoreCase) &&
                        !n.Contains("arm", StringComparison.OrdinalIgnoreCase) &&
                        !n.Contains("symbols", StringComparison.OrdinalIgnoreCase) &&
                        !n.Contains("pdb", StringComparison.OrdinalIgnoreCase) &&
                        !n.Contains("installer", StringComparison.OrdinalIgnoreCase)),
                    "Azahar"),
                "ruffle_standalone" => (
                    new[] { "https://api.github.com/repos/ruffle-rs/ruffle/releases?per_page=10" },
                    (Func<string, bool>)(n => n.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && n.Contains("windows-x86_64", StringComparison.OrdinalIgnoreCase) && !n.Contains("web", StringComparison.OrdinalIgnoreCase) && !n.Contains("extension", StringComparison.OrdinalIgnoreCase)),
                    "Ruffle"),
                "eka2l1_standalone" => (
                    new[] { "https://api.github.com/repos/EKA2L1/EKA2L1/releases?per_page=10" },
                    (Func<string, bool>)(n => n.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && n.Contains("windows", StringComparison.OrdinalIgnoreCase) && !n.Contains("arm", StringComparison.OrdinalIgnoreCase)),
                    "EKA2L1"),
                _ => (Array.Empty<string>(), (Func<string, bool>)(_ => false), coreId)
            };

            string tempZip = Path.Combine(Path.GetTempPath(), $"greyemu_{coreId}_{Guid.NewGuid():N}.zip");
            try
            {
                onProgress?.Invoke(null);
                onStatus($"Fetching {label}...");
                string? assetUrl = null;

                foreach (string apiUrl in apis)
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(await http.GetStringAsync(apiUrl));
                        foreach (var rel in doc.RootElement.EnumerateArray())
                        {
                            if (rel.TryGetProperty("draft", out var draftProp) && draftProp.GetBoolean()) continue;
                            if (!rel.TryGetProperty("assets", out var assets)) continue;
                            foreach (var asset in assets.EnumerateArray())
                            {
                                string name = asset.GetProperty("name").GetString() ?? "";
                                string dl = asset.GetProperty("browser_download_url").GetString() ?? "";
                                if (predicate(name))
                                {
                                    assetUrl = dl;
                                    if (name.Contains("msvc", StringComparison.OrdinalIgnoreCase) ||
                                        name.Contains("msys2", StringComparison.OrdinalIgnoreCase) ||
                                        name.Contains("mxe", StringComparison.OrdinalIgnoreCase) ||
                                        name.Contains("x86_64", StringComparison.OrdinalIgnoreCase) ||
                                        name.Contains("x64", StringComparison.OrdinalIgnoreCase) ||
                                        name.Contains("portable", StringComparison.OrdinalIgnoreCase))
                                        break;
                                }
                            }
                            if (assetUrl != null) break;
                        }
                        if (assetUrl != null) break;
                    }
                    catch { }
                }

                if (string.IsNullOrEmpty(assetUrl)) return (false, "Release Not Found");

                bool downloaded = await DownloadFileWithProgressAsync(http, assetUrl, tempZip, onStatus, onProgress, "Downloading");
                if (!downloaded) return (false, "Download Failed");

                onProgress?.Invoke(null);
                onStatus($"Extracting {label}...");
                await Task.Run(() =>
                {
                    if (Directory.Exists(targetDir)) Directory.Delete(targetDir, true);
                    Directory.CreateDirectory(targetDir);
                    ZipFile.ExtractToDirectory(tempZip, targetDir, overwriteFiles: true);
                    PreparePortableLayout(targetDir, coreId);
                });

                return IsInstalled(runtimeRootDir, coreId) ? (true, "Installed") : (false, "EXE Not Found");
            }
            catch { return (false, "Download Failed"); }
            finally { try { if (File.Exists(tempZip)) File.Delete(tempZip); } catch { } }
        }

        private static async Task<(bool Ok, string Status)> DownloadPcsx2Async(
            HttpClient http, string runtimeRootDir, string targetDir, Action<string> onStatus, Action<double?>? onProgress)
        {
            string tempArchive = Path.Combine(Path.GetTempPath(), $"greyemu_pcsx2_{Guid.NewGuid():N}.7z");
            try
            {
                onProgress?.Invoke(null);
                onStatus("Fetching PCSX2...");
                string? archiveUrl = null;

                using (var doc = JsonDocument.Parse(await http.GetStringAsync("https://api.github.com/repos/PCSX2/pcsx2/releases?per_page=10")))
                {
                    foreach (var rel in doc.RootElement.EnumerateArray())
                    {
                        if (rel.TryGetProperty("draft", out var draftProp) && draftProp.GetBoolean()) continue;
                        if (!rel.TryGetProperty("assets", out var assets)) continue;
                        foreach (var asset in assets.EnumerateArray())
                        {
                            string name = asset.GetProperty("name").GetString() ?? "";
                            string dl = asset.GetProperty("browser_download_url").GetString() ?? "";
                            if ((name.EndsWith(".7z", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) &&
                                name.Contains("windows", StringComparison.OrdinalIgnoreCase) &&
                                name.Contains("x64", StringComparison.OrdinalIgnoreCase) &&
                                name.Contains("Qt", StringComparison.OrdinalIgnoreCase) &&
                                !name.Contains("installer", StringComparison.OrdinalIgnoreCase) &&
                                !name.Contains("symbols", StringComparison.OrdinalIgnoreCase) &&
                                !name.Contains("pdb", StringComparison.OrdinalIgnoreCase))
                            {
                                archiveUrl = dl;
                                break;
                            }
                        }
                        if (archiveUrl != null) break;
                    }
                }

                if (string.IsNullOrEmpty(archiveUrl)) return (false, "Release Not Found");

                bool isZip = archiveUrl.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
                if (isZip) tempArchive = Path.ChangeExtension(tempArchive, ".zip");

                bool downloaded = await DownloadFileWithProgressAsync(http, archiveUrl, tempArchive, onStatus, onProgress, "Downloading");
                if (!downloaded) return (false, "Download Failed");
                if (!HasValidArchiveHeader(tempArchive, isZip)) return (false, "Corrupt Archive");

                onProgress?.Invoke(null);
                onStatus("Extracting PCSX2...");
                bool extracted;
                if (isZip)
                {
                    extracted = await Task.Run(() =>
                    {
                        if (Directory.Exists(targetDir)) Directory.Delete(targetDir, true);
                        Directory.CreateDirectory(targetDir);
                        ZipFile.ExtractToDirectory(tempArchive, targetDir, overwriteFiles: true);
                        PreparePortableLayout(targetDir, "pcsx2_standalone");
                        return true;
                    });
                }
                else
                {
                    if (Directory.Exists(targetDir)) Directory.Delete(targetDir, true);
                    Directory.CreateDirectory(targetDir);
                    extracted = await Extract7zArchiveAsync(http, runtimeRootDir, tempArchive, targetDir, onStatus);
                    if (extracted) PreparePortableLayout(targetDir, "pcsx2_standalone");
                }

                if (!extracted) return (false, "7z Extract Failed");
                return IsInstalled(runtimeRootDir, "pcsx2_standalone") ? (true, "Installed") : (false, "EXE Not Found");
            }
            catch { return (false, "Download Failed"); }
            finally { try { if (File.Exists(tempArchive)) File.Delete(tempArchive); } catch { } }
        }

        private static async Task<string?> ResolveDolphinArchiveUrlAsync(HttpClient http)
        {
            var candidateUrls = new List<string>();

            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                using var req = new HttpRequestMessage(HttpMethod.Get, "https://dolphin-emu.org/download/");
                req.Headers.UserAgent.ParseAdd(BrowserUserAgent);
                using var resp = await _fastDlHttp.SendAsync(req, cts.Token);
                if (resp.IsSuccessStatusCode)
                {
                    string html = await resp.Content.ReadAsStringAsync();
                    var m = Regex.Match(html, @"https://dl\.dolphin-emu\.org/(?:releases|builds)/[^\s""'<>]+?(?:x64|win64)[^\s""'<>]*?\.(?:7z|zip)", RegexOptions.IgnoreCase);
                    if (m.Success) candidateUrls.Add(m.Value);
                }
            }
            catch { }

            try
            {
                using var doc = JsonDocument.Parse(await http.GetStringAsync("https://api.github.com/repos/dolphin-emu/dolphin/tags?per_page=25"));
                foreach (var tagObj in doc.RootElement.EnumerateArray())
                {
                    string tag = tagObj.GetProperty("name").GetString() ?? "";
                    if (Regex.IsMatch(tag, @"^\d{4}[a-z]?$"))
                    {
                        string u = $"https://dl.dolphin-emu.org/releases/{tag}/dolphin-{tag}-x64.7z";
                        if (!candidateUrls.Contains(u)) candidateUrls.Add(u);
                    }
                }
            }
            catch { }

            foreach (string stableTag in new[] { "2609b", "2609a", "2609", "2606a", "2606", "2603a", "2512", "2509" })
            {
                string u = $"https://dl.dolphin-emu.org/releases/{stableTag}/dolphin-{stableTag}-x64.7z";
                if (!candidateUrls.Contains(u)) candidateUrls.Add(u);
            }

            foreach (string url in candidateUrls)
            {
                try
                {
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(8));
                    using var headReq = new HttpRequestMessage(HttpMethod.Head, url);
                    headReq.Headers.UserAgent.ParseAdd(BrowserUserAgent);
                    using var headResp = await _fastDlHttp.SendAsync(headReq, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                    if (headResp.IsSuccessStatusCode && (headResp.Content.Headers.ContentLength ?? 0) > 5L * 1024 * 1024)
                        return url;
                }
                catch { }
            }

            return null;
        }

        private static async Task<(bool Ok, string Status)> DownloadDolphinAsync(
            HttpClient http, string runtimeRootDir, string targetDir, Action<string> onStatus, Action<double?>? onProgress)
        {
            string tempArchive = Path.Combine(Path.GetTempPath(), $"greyemu_dolphin_{Guid.NewGuid():N}.7z");
            try
            {
                onProgress?.Invoke(null);
                onStatus("Fetching Dolphin...");
                string? archiveUrl = await ResolveDolphinArchiveUrlAsync(http);
                if (string.IsNullOrEmpty(archiveUrl)) return (false, "Release Not Found");

                bool isZip = archiveUrl.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
                if (isZip) tempArchive = Path.ChangeExtension(tempArchive, ".zip");

                bool downloaded = await DownloadFileWithProgressAsync(http, archiveUrl, tempArchive, onStatus, onProgress, "Downloading", useBrowserUserAgent: true);
                if (!downloaded) return (false, "Download Failed");

                if (!HasValidArchiveHeader(tempArchive, isZip))
                {
                    try { File.Delete(GetPartCachePath(archiveUrl)); } catch { }
                    return (false, "Corrupt Archive");
                }

                onProgress?.Invoke(null);
                onStatus("Extracting Dolphin...");
                bool extracted;
                if (isZip)
                {
                    extracted = await Task.Run(() =>
                    {
                        if (Directory.Exists(targetDir)) Directory.Delete(targetDir, true);
                        Directory.CreateDirectory(targetDir);
                        ZipFile.ExtractToDirectory(tempArchive, targetDir, overwriteFiles: true);
                        PreparePortableLayout(targetDir, "dolphin_standalone");
                        return true;
                    });
                }
                else
                {
                    if (Directory.Exists(targetDir)) Directory.Delete(targetDir, true);
                    Directory.CreateDirectory(targetDir);
                    extracted = await Extract7zArchiveAsync(http, runtimeRootDir, tempArchive, targetDir, onStatus);
                    if (extracted) PreparePortableLayout(targetDir, "dolphin_standalone");
                }

                if (!extracted) return (false, "7z Extract Failed");
                return IsInstalled(runtimeRootDir, "dolphin_standalone") ? (true, "Installed") : (false, "EXE Not Found");
            }
            catch { return (false, "Download Failed"); }
            finally { try { if (File.Exists(tempArchive)) File.Delete(tempArchive); } catch { } }
        }

        private static bool RunExtractorProcess(string exePath, string[] args, string destinationDir)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = exePath,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                foreach (string a in args) psi.ArgumentList.Add(a);
                using var proc = Process.Start(psi);
                if (proc != null && proc.WaitForExit(180000) && proc.ExitCode == 0)
                    return Directory.EnumerateFiles(destinationDir, "*.exe", SearchOption.AllDirectories).Any();
            }
            catch { }
            return false;
        }

        private static async Task<bool> Extract7zArchiveAsync(
            HttpClient http, string runtimeRootDir, string archivePath, string destinationDir, Action<string> onStatus)
        {
            foreach (string sz in new[] { @"C:\Program Files\7-Zip\7z.exe", @"C:\Program Files (x86)\7-Zip\7z.exe" })
            {
                if (File.Exists(sz) && await Task.Run(() => RunExtractorProcess(sz, new[] { "x", archivePath, $"-o{destinationDir}", "-y" }, destinationDir)))
                    return true;
            }

            string toolsDir = Path.Combine(runtimeRootDir, "tools");
            string local7zr = Path.Combine(toolsDir, "7zr.exe");
            if (File.Exists(local7zr) && await Task.Run(() => RunExtractorProcess(local7zr, new[] { "x", archivePath, $"-o{destinationDir}", "-y" }, destinationDir)))
                return true;

            if (await Task.Run(() => RunExtractorProcess("tar.exe", new[] { "-xf", archivePath, "-C", destinationDir }, destinationDir)))
                return true;

            try
            {
                onStatus("Fetching 7z Tool...");
                Directory.CreateDirectory(toolsDir);
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(25));
                using var req = new HttpRequestMessage(HttpMethod.Get, SevenZipStandaloneUrl);
                req.Headers.UserAgent.ParseAdd(BrowserUserAgent);
                using var resp = await _fastDlHttp.SendAsync(req, cts.Token);
                if (resp.IsSuccessStatusCode)
                {
                    await File.WriteAllBytesAsync(local7zr, await resp.Content.ReadAsByteArrayAsync());
                    onStatus("Extracting...");
                    if (await Task.Run(() => RunExtractorProcess(local7zr, new[] { "x", archivePath, $"-o{destinationDir}", "-y" }, destinationDir)))
                        return true;
                }
            }
            catch { }

            return false;
        }

        private static void PreparePortableLayout(string engineDir, string coreId)
        {
            try
            {
                if (coreId.Equals("xenia_standalone", StringComparison.OrdinalIgnoreCase) ||
                    coreId.Equals("dolphin_standalone", StringComparison.OrdinalIgnoreCase))
                {
                    string exeDir = Directory.EnumerateFiles(engineDir, "*.exe", SearchOption.AllDirectories)
                        .Select(Path.GetDirectoryName).FirstOrDefault(d => !string.IsNullOrEmpty(d)) ?? engineDir;
                    string portableFlag = Path.Combine(exeDir, "portable.txt");
                    if (!File.Exists(portableFlag)) File.WriteAllText(portableFlag, string.Empty);
                }
                else if (coreId.Equals("azahar_standalone", StringComparison.OrdinalIgnoreCase))
                {
                    string exeDir = Directory.EnumerateFiles(engineDir, "*.exe", SearchOption.AllDirectories)
                        .Select(Path.GetDirectoryName).FirstOrDefault(d => !string.IsNullOrEmpty(d)) ?? engineDir;
                    Directory.CreateDirectory(Path.Combine(exeDir, "user"));
                }
                else if (coreId.Equals("pcsx2_standalone", StringComparison.OrdinalIgnoreCase))
                {
                    string exeDir = Directory.EnumerateFiles(engineDir, "*.exe", SearchOption.AllDirectories)
                        .Select(Path.GetDirectoryName).FirstOrDefault(d => !string.IsNullOrEmpty(d)) ?? engineDir;
                    string portableTxt = Path.Combine(exeDir, "portable.txt");
                    if (!File.Exists(portableTxt)) File.WriteAllText(portableTxt, string.Empty);
                    string portableIni = Path.Combine(exeDir, "portable.ini");
                    if (!File.Exists(portableIni)) File.WriteAllText(portableIni, string.Empty);
                }
            }
            catch { }
        }

        private static string UpsertIniKey(string content, string section, string key, string value)
        {
            var lines = content.Replace("\r\n", "\n").Split('\n').ToList();
            string header = $"[{section}]";
            int secIdx = lines.FindIndex(l => l.Trim().Equals(header, StringComparison.OrdinalIgnoreCase));

            if (secIdx < 0)
            {
                if (lines.Count > 0 && !string.IsNullOrWhiteSpace(lines[^1])) lines.Add(string.Empty);
                lines.Add(header);
                lines.Add($"{key} = {value}");
                return string.Join(Environment.NewLine, lines);
            }

            for (int i = secIdx + 1; i < lines.Count; i++)
            {
                string trimmed = lines[i].Trim();
                if (trimmed.StartsWith('[') && trimmed.EndsWith(']')) break;
                int eq = trimmed.IndexOf('=');
                if (eq > 0 && trimmed[..eq].Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
                {
                    lines[i] = $"{key} = {value}";
                    return string.Join(Environment.NewLine, lines);
                }
            }

            lines.Insert(secIdx + 1, $"{key} = {value}");
            return string.Join(Environment.NewLine, lines);
        }

        // ================= UNIFIED LAUNCHER =================

        private static string ToTomlPath(string path) => Path.GetFullPath(path).Replace('\\', '/');

        public bool Start(string runtimeRootDir, string systemDir, string coreId, string romPath, string gpuRenderer, out string error)
        {
            Stop();
            error = string.Empty;

            string? exe = FindEngineExe(runtimeRootDir, coreId);
            if (string.IsNullOrEmpty(exe))
            {
                error = "Engine is not installed. Install it from Core Manager first.";
                return false;
            }

            string fullRom = Path.GetFullPath(romPath);
            string workDir = Path.GetDirectoryName(exe) ?? GetEngineDir(runtimeRootDir, coreId);
            var psi = new ProcessStartInfo { FileName = exe, WorkingDirectory = workDir, UseShellExecute = false };
            string titleHint;

            try
            {
                switch (coreId.ToLowerInvariant())
                {
                    case "android_standalone":
                    {
                        if (!AndroidHost.EnsureHypervisorReady(out error))
                            return false;

                        AndroidHost.EnsureGamingAvdConfig(runtimeRootDir);
                        bool useQuickBoot = AndroidHost.HasCleanSnapshot(runtimeRootDir);

                        psi.CreateNoWindow = true;
                        AndroidHost.ApplyPortableEnv(psi, runtimeRootDir);
                        psi.ArgumentList.Add("-avd");
                        psi.ArgumentList.Add(AndroidHost.AvdName);
                        psi.ArgumentList.Add("-gpu");
                        psi.ArgumentList.Add("host");
                        psi.ArgumentList.Add("-feature");
                        psi.ArgumentList.Add("-Vulkan");
                        if (!useQuickBoot)
                            psi.ArgumentList.Add("-no-snapshot-load");
                        psi.ArgumentList.Add("-port");
                        psi.ArgumentList.Add(AndroidHost.EmulatorPort.ToString());

                        return StartAndroidGameOnly(psi, runtimeRootDir, fullRom, useQuickBoot, out error);
                    }

                    case "xemu_standalone":
                    {
                        string xemuSysDir = Path.Combine(systemDir, "xemu");
                        var (mcpx, bios, hdd) = SystemCatalog.FindXboxSystemFiles(xemuSysDir);
                        if (mcpx == null || bios == null || hdd == null)
                        {
                            error = $"Original Xbox requires valid MCPX Boot ROM, Flash BIOS (.bin), and HDD Image (.qcow2).\n{SystemCatalog.GetXboxMissingSummary(xemuSysDir)}";
                            return false;
                        }

                        Directory.CreateDirectory(xemuSysDir);
                        string eepromPath = Path.Combine(xemuSysDir, "eeprom.bin");
                        string tomlPath = Path.Combine(xemuSysDir, "xemu.toml");
                        string renderer = gpuRenderer.Equals("Vulkan", StringComparison.OrdinalIgnoreCase) ? "VULKAN" : "OPENGL";

                        var toml = new StringBuilder();
                        toml.AppendLine("[general]");
                        toml.AppendLine("show_welcome = false");
                        toml.AppendLine();
                        toml.AppendLine("[display]");
                        toml.AppendLine($"renderer = '{renderer}'");
                        toml.AppendLine();
                        toml.AppendLine("[display.ui]");
                        toml.AppendLine("show_menubar = false");
                        toml.AppendLine("show_notifications = false");
                        toml.AppendLine();
                        toml.AppendLine("[sys]");
                        toml.AppendLine("mem_limit = '64'");
                        toml.AppendLine();
                        toml.AppendLine("[sys.files]");
                        toml.AppendLine($"bootrom_path = '{ToTomlPath(mcpx)}'");
                        toml.AppendLine($"flashrom_path = '{ToTomlPath(bios)}'");
                        toml.AppendLine($"eeprom_path = '{ToTomlPath(eepromPath)}'");
                        toml.AppendLine($"hdd_path = '{ToTomlPath(hdd)}'");
                        toml.AppendLine($"dvd_path = '{ToTomlPath(fullRom)}'");
                        File.WriteAllText(tomlPath, toml.ToString(), new UTF8Encoding(false));

                        psi.ArgumentList.Add("-config_path");
                        psi.ArgumentList.Add(tomlPath);
                        psi.ArgumentList.Add("-dvd_path");
                        psi.ArgumentList.Add(fullRom);
                        titleHint = "xemu";
                        break;
                    }

                    case "xenia_standalone":
                    {
                        string portableFlag = Path.Combine(workDir, "portable.txt");
                        if (!File.Exists(portableFlag)) File.WriteAllText(portableFlag, string.Empty);
                        string gpuArg = gpuRenderer switch { "D3D12" => "d3d12", "Vulkan" => "vulkan", _ => "any" };
                        psi.ArgumentList.Add("--fullscreen=false");
                        psi.ArgumentList.Add($"--gpu={gpuArg}");
                        psi.ArgumentList.Add(fullRom);
                        titleHint = "xenia";
                        break;
                    }

                    case "pcsx2_standalone":
                    {
                        string ps2BiosDir = Path.Combine(systemDir, "pcsx2", "bios");
                        if (!SystemCatalog.IsBiosReady("ps2", systemDir))
                        {
                            error = "PlayStation 2 requires a valid PS2 BIOS (.bin / .rom0) in System\\pcsx2\\bios.";
                            return false;
                        }

                        string portableTxt = Path.Combine(workDir, "portable.txt");
                        if (!File.Exists(portableTxt)) File.WriteAllText(portableTxt, string.Empty);
                        string portableIni = Path.Combine(workDir, "portable.ini");
                        if (!File.Exists(portableIni)) File.WriteAllText(portableIni, string.Empty);

                        string pcsx2BiosDir = Path.Combine(workDir, "bios");
                        Directory.CreateDirectory(pcsx2BiosDir);
                        foreach (string f in Directory.EnumerateFiles(ps2BiosDir))
                        {
                            string dst = Path.Combine(pcsx2BiosDir, Path.GetFileName(f));
                            if (!File.Exists(dst)) File.Copy(f, dst, overwrite: false);
                        }

                        string inisDir = Path.Combine(workDir, "inis");
                        Directory.CreateDirectory(inisDir);
                        string pcsx2Ini = Path.Combine(inisDir, "PCSX2.ini");
                        string iniContent = File.Exists(pcsx2Ini) ? File.ReadAllText(pcsx2Ini) : string.Empty;

                        iniContent = UpsertIniKey(iniContent, "UI", "SetupWizardIncomplete", "false");
                        iniContent = UpsertIniKey(iniContent, "UI", "ConfirmShutdown", "false");
                        iniContent = UpsertIniKey(iniContent, "UI", "StartPaused", "false");
                        iniContent = UpsertIniKey(iniContent, "UI", "StartFullscreen", "false");
                        iniContent = UpsertIniKey(iniContent, "UI", "ShowStatusBar", "false");
                        iniContent = UpsertIniKey(iniContent, "UI", "RenderToSeparateWindow", "true");
                        iniContent = UpsertIniKey(iniContent, "UI", "HideMainWindowWhenRunning", "true");
                        iniContent = UpsertIniKey(iniContent, "UI", "EnableDiscordPresence", "false");

                        iniContent = UpsertIniKey(iniContent, "AutoUpdater", "CheckAtStartup", "false");
                        iniContent = UpsertIniKey(iniContent, "Folders", "Bios", "bios");

                        string gsRenderer = gpuRenderer switch
                        {
                            "Vulkan" => "14",
                            "D3D12" => "19",
                            _ => "-1"
                        };
                        iniContent = UpsertIniKey(iniContent, "EmuCore/GS", "Renderer", gsRenderer);

                        if (!iniContent.Contains("[Pad1]", StringComparison.OrdinalIgnoreCase))
                        {
                            iniContent += Environment.NewLine +
                                "[InputSources]" + Environment.NewLine +
                                "Keyboard = true" + Environment.NewLine +
                                "Mouse = true" + Environment.NewLine +
                                "SDL = true" + Environment.NewLine +
                                "XInput = true" + Environment.NewLine + Environment.NewLine +
                                "[Pad1]" + Environment.NewLine +
                                "Type = DualShock2" + Environment.NewLine +
                                "Up = Keyboard/Up" + Environment.NewLine +
                                "Down = Keyboard/Down" + Environment.NewLine +
                                "Left = Keyboard/Left" + Environment.NewLine +
                                "Right = Keyboard/Right" + Environment.NewLine +
                                "LUp = Keyboard/W" + Environment.NewLine +
                                "LDown = Keyboard/S" + Environment.NewLine +
                                "LLeft = Keyboard/A" + Environment.NewLine +
                                "LRight = Keyboard/D" + Environment.NewLine +
                                "Cross = Keyboard/Z" + Environment.NewLine +
                                "Circle = Keyboard/X" + Environment.NewLine +
                                "Square = Keyboard/C" + Environment.NewLine +
                                "Triangle = Keyboard/V" + Environment.NewLine +
                                "Start = Keyboard/Return" + Environment.NewLine +
                                "Select = Keyboard/Backspace" + Environment.NewLine +
                                "L1 = Keyboard/Q" + Environment.NewLine +
                                "R1 = Keyboard/E" + Environment.NewLine +
                                "L2 = Keyboard/1" + Environment.NewLine +
                                "R2 = Keyboard/3" + Environment.NewLine;
                        }

                        File.WriteAllText(pcsx2Ini, iniContent, new UTF8Encoding(false));

                        psi.ArgumentList.Add("-batch");
                        psi.ArgumentList.Add("-fastboot");
                        psi.ArgumentList.Add("--");
                        psi.ArgumentList.Add(fullRom);
                        titleHint = "PCSX2";
                        break;
                    }

                    case "ppsspp_standalone":
                    {
                        psi.ArgumentList.Add(fullRom);
                        titleHint = "PPSSPP";
                        break;
                    }

                    case "dolphin_standalone":
                    {
                        string portableFlag = Path.Combine(workDir, "portable.txt");
                        if (!File.Exists(portableFlag)) File.WriteAllText(portableFlag, string.Empty);
                        psi.ArgumentList.Add("-b");
                        psi.ArgumentList.Add("-e");
                        psi.ArgumentList.Add(fullRom);
                        titleHint = "Dolphin";
                        break;
                    }

                    case "rmg_standalone":
                    {
                        psi.ArgumentList.Add("--nogui");
                        psi.ArgumentList.Add(fullRom);
                        titleHint = "RMG";
                        break;
                    }

                    case "flycast_standalone":
                    {
                        psi.ArgumentList.Add(fullRom);
                        titleHint = "Flycast";
                        break;
                    }

                    case "azahar_standalone":
                    {
                        Directory.CreateDirectory(Path.Combine(workDir, "user"));
                        psi.ArgumentList.Add(fullRom);
                        titleHint = "Azahar";
                        break;
                    }

                    case "ruffle_standalone":
                    {
                        if (gpuRenderer.Equals("Vulkan", StringComparison.OrdinalIgnoreCase)) { psi.ArgumentList.Add("--graphics"); psi.ArgumentList.Add("vulkan"); }
                        else if (gpuRenderer.Equals("D3D12", StringComparison.OrdinalIgnoreCase)) { psi.ArgumentList.Add("--graphics"); psi.ArgumentList.Add("dx12"); }
                        psi.ArgumentList.Add(fullRom);
                        titleHint = "Ruffle";
                        break;
                    }

                    case "eka2l1_standalone":
                    {
                        psi.ArgumentList.Add(fullRom);
                        titleHint = "EKA2L1";
                        break;
                    }

                    default:
                        error = $"Unsupported standalone engine: {coreId}";
                        return false;
                }

                return StartAndDockProcess(psi, coreId, titleHint, out error);
            }
            catch (Exception ex) { error = $"Failed to launch engine:\n{ex.Message}"; return false; }
        }

        private bool StartAndDockProcess(ProcessStartInfo psi, string coreId, string titleHint, out string error)
        {
            error = string.Empty;
            var existingWindows = SnapshotVisibleWindows();

            var proc = new Process { StartInfo = psi };
            if (!proc.Start())
            {
                proc.Dispose();
                error = $"Failed to start {titleHint} engine.";
                return false;
            }

            int token = ++_launchToken;
            _process = proc;
            ActiveCoreId = coreId;
            _isActive = true;
            _ = DockWindowAsync(proc, token, titleHint, existingWindows);
            return true;
        }

        // ================= ANDROID GAME-ONLY HIDDEN BOOT + DOCKING =================

        private bool StartAndroidGameOnly(ProcessStartInfo psi, string runtimeRootDir, string apkPath, bool useQuickBoot, out string error)
        {
            error = string.Empty;
            var existingWindows = SnapshotVisibleWindows();

            int token = ++_launchToken;
            ActiveCoreId = "android_standalone";
            _activeRuntimeRoot = runtimeRootDir;
            _activeAndroidPkg = null;
            _isActive = true;
            _androidBooting = true;
            _androidBootCompleted = false;
            _androidCts = new CancellationTokenSource();

            _ = DockAndroidGameAsync(psi, token, runtimeRootDir, apkPath, useQuickBoot, existingWindows, _androidCts.Token);
            return true;
        }

        private static IntPtr FindAndroidMainWindow(HashSet<IntPtr> existingWindows, out uint emuPid)
        {
            IntPtr found = IntPtr.Zero;
            uint foundPid = 0;
            int bestArea = 0;

            EnumWindows((hWnd, _) =>
            {
                if (!IsWindow(hWnd)) return true;
                if (existingWindows.Contains(hWnd)) return true;

                var title = new StringBuilder(256);
                GetWindowText(hWnd, title, title.Capacity);
                string t = title.ToString();
                if (!t.Contains("Android Emulator", StringComparison.OrdinalIgnoreCase)) return true;

                if (!GetWindowRect(hWnd, out RECT r)) return true;
                int w = r.Right - r.Left, h = r.Bottom - r.Top;
                int area = Math.Max(0, w) * Math.Max(0, h);
                if (area >= bestArea)
                {
                    bestArea = area;
                    found = hWnd;
                    GetWindowThreadProcessId(hWnd, out foundPid);
                }
                return true;
            }, IntPtr.Zero);

            emuPid = foundPid;
            return found;
        }

        private static void ParkWindowBehindOwner(IntPtr hwnd, int x, int y, int w, int h, ref bool positionedOnce)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;

            long ex = GetWindowLongPtrW(hwnd, GWL_EXSTYLE).ToInt64();
            if ((ex & WS_EX_TOOLWINDOW) == 0 || (ex & WS_EX_APPWINDOW) != 0)
            {
                ex = (ex & ~WS_EX_APPWINDOW) | WS_EX_TOOLWINDOW;
                SetWindowLongPtrW(hwnd, GWL_EXSTYLE, new IntPtr(ex));
            }

            if (GetWindowLongPtrW(hwnd, GWLP_HWNDPARENT) != IntPtr.Zero)
                SetWindowLongPtrW(hwnd, GWLP_HWNDPARENT, IntPtr.Zero);

            if (!positionedOnce && w > 120 && h > 120)
            {
                // Keep on the real monitor directly behind GREY.EMU so AMD OpenGL never suspends
                SetWindowPos(hwnd, HWND_BOTTOM, x, y, w, h, SWP_NOACTIVATE | SWP_ASYNCWINDOWPOS);
                positionedOnce = true;
            }
            else
            {
                SetWindowPos(hwnd, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE | SWP_ASYNCWINDOWPOS);
            }
        }

        private static void HideAllWindowsOfPid(uint pid, IntPtr exceptHwnd)
        {
            if (pid == 0) return;
            EnumWindows((hWnd, _) =>
            {
                if (hWnd == exceptHwnd || !IsWindowVisible(hWnd)) return true;
                GetWindowThreadProcessId(hWnd, out uint winPid);
                if (winPid == pid)
                    ShowWindowAsync(hWnd, SW_HIDE);
                return true;
            }, IntPtr.Zero);
        }

        private void ApplyAndroidDockStyle(IntPtr hwnd)
        {
            IntPtr ownerHwnd = new WindowInteropHelper(_owner).Handle;

            long exStyle = GetWindowLongPtrW(hwnd, GWL_EXSTYLE).ToInt64();
            exStyle &= ~(WS_EX_APPWINDOW | WS_EX_WINDOWEDGE | WS_EX_CLIENTEDGE | WS_EX_DLGMODALFRAME | WS_EX_STATICEDGE);
            exStyle |= WS_EX_TOOLWINDOW;
            SetWindowLongPtrW(hwnd, GWL_EXSTYLE, new IntPtr(exStyle));

            if (ownerHwnd != IntPtr.Zero)
                SetWindowLongPtrW(hwnd, GWLP_HWNDPARENT, ownerHwnd);

            // Clear any window region so AMD Radeon OpenGL swapchain stays intact
            SetWindowRgn(hwnd, IntPtr.Zero, true);
            try { int noRound = 1; DwmSetWindowAttribute(hwnd, 33, ref noRound, sizeof(int)); } catch { }
            _hidden = false;
        }

        private async Task DockAndroidGameAsync(
            ProcessStartInfo psi, int token, string runtimeRootDir, string apkPath, bool useQuickBoot, HashSet<IntPtr> existingWindows, CancellationToken ct)
        {
            void Notify(string msg) => _owner.Dispatcher.BeginInvoke(() => StatusChanged?.Invoke(msg));

            try
            {
                Notify(useQuickBoot ? "Quick-booting Android..." : "Booting Android engine (first run)...");

                int parkX = 120, parkY = 120, parkW = 360, parkH = 640;
                await _owner.Dispatcher.InvokeAsync(() =>
                {
                    if (TryComputeAndroidRect(out int ax, out int ay, out int aw, out int ah))
                    {
                        parkX = ax; parkY = ay; parkW = aw; parkH = ah;
                    }
                });

                await AndroidHost.EnsureAdbServerRunningAsync(runtimeRootDir, ct);
                if (token != _launchToken || ct.IsCancellationRequested) return;

                var proc = new Process { StartInfo = psi };
                if (!proc.Start())
                {
                    proc.Dispose();
                    Notify("Failed to start Android engine.");
                    await _owner.Dispatcher.InvokeAsync(() => { Stop(); Exited?.Invoke(); });
                    return;
                }
                _process = proc;

                var hideWatcher = Task.Run(async () =>
                {
                    bool positionedOnce = false;
                    while (_androidBooting && token == _launchToken && !ct.IsCancellationRequested)
                    {
                        IntPtr mainWin = FindAndroidMainWindow(existingWindows, out uint pid);
                        if (mainWin != IntPtr.Zero)
                        {
                            _hwnd = mainWin;
                            if (pid != 0) _trackedPid = pid;
                            ParkWindowBehindOwner(mainWin, parkX, parkY, parkW, parkH, ref positionedOnce);
                            HideAllWindowsOfPid(pid, mainWin);
                        }
                        try { await Task.Delay(120, ct); } catch { break; }
                    }
                }, ct);

                bool booted = await AndroidHost.WaitForBootCompletedAsync(
                    runtimeRootDir, proc, () => token != _launchToken, Notify, ct);

                if (token != _launchToken || ct.IsCancellationRequested) return;

                if (!booted)
                {
                    AndroidHost.ClearSnapshotMarker(runtimeRootDir);
                    Notify("Android engine failed to boot.");
                    await _owner.Dispatcher.InvokeAsync(() => { Stop(); Exited?.Invoke(); });
                    return;
                }

                _androidBootCompleted = true;
                AndroidHost.MarkSnapshotClean(runtimeRootDir);

                await AndroidHost.ApplyGameOnlySystemUiAsync(runtimeRootDir, ct);

                var (ok, pkgName, installErr) = await AndroidHost.InstallAndLaunchPackageAsync(
                    runtimeRootDir, apkPath, Notify, ct);

                if (token != _launchToken || ct.IsCancellationRequested) return;

                if (!ok || string.IsNullOrWhiteSpace(pkgName))
                {
                    Notify($"Android error: {installErr}");
                    await _owner.Dispatcher.InvokeAsync(() =>
                    {
                        MessageBox.Show(installErr, "Android Launch Failed - GREY.EMU", MessageBoxButton.OK, MessageBoxImage.Warning);
                        Stop();
                        Exited?.Invoke();
                    });
                    return;
                }

                _activeAndroidPkg = pkgName;

                await Task.Delay(1500, ct);
                if (token != _launchToken || ct.IsCancellationRequested) return;

                var winSw = Stopwatch.StartNew();
                while (_hwnd == IntPtr.Zero && winSw.ElapsedMilliseconds < 5000 && token == _launchToken)
                {
                    _hwnd = FindAndroidMainWindow(existingWindows, out uint pid);
                    if (pid != 0) _trackedPid = pid;
                    if (_hwnd == IntPtr.Zero) await Task.Delay(50, ct);
                }

                _androidBooting = false;
                try { await hideWatcher; } catch { }

                if (token != _launchToken || _hwnd == IntPtr.Zero || !IsWindow(_hwnd))
                {
                    await _owner.Dispatcher.InvokeAsync(() => { Stop(); Exited?.Invoke(); });
                    return;
                }

                await _owner.Dispatcher.InvokeAsync(() =>
                {
                    if (token != _launchToken || _hwnd == IntPtr.Zero || !IsWindow(_hwnd)) return;
                    HideAllWindowsOfPid(_trackedPid, _hwnd);
                    ApplyAndroidDockStyle(_hwnd);
                    SyncBounds(forceFrameChanged: true, activate: true);
                    _syncTimer.Start();
                    if (_trackedPid != 0) ProcessAudioHelper.SetProcessVolume(_trackedPid, _volume, _muted);
                });

                await Task.Delay(800, ct);
                if (token == _launchToken && _hwnd != IntPtr.Zero && IsWindow(_hwnd))
                {
                    await _owner.Dispatcher.InvokeAsync(() =>
                    {
                        HideAllWindowsOfPid(_trackedPid, _hwnd);
                        SyncBounds(forceFrameChanged: false, activate: false);
                        if (_trackedPid != 0) ProcessAudioHelper.SetProcessVolume(_trackedPid, _volume, _muted);
                    });
                }

                await Task.Delay(5000, ct);
                int homeHits = 0;
                while (token == _launchToken && _isActive && !ct.IsCancellationRequested)
                {
                    bool onHome = await AndroidHost.IsOnHomeLauncherAsync(runtimeRootDir, pkgName, ct);
                    if (onHome)
                    {
                        homeHits++;
                        if (homeHits >= 2)
                        {
                            await _owner.Dispatcher.InvokeAsync(() =>
                            {
                                if (token != _launchToken) return;
                                Stop();
                                Exited?.Invoke();
                            });
                            return;
                        }
                    }
                    else
                    {
                        homeHits = 0;
                    }
                    await Task.Delay(2000, ct);
                }
            }
            catch (OperationCanceledException) { }
            catch
            {
                if (token == _launchToken)
                    await _owner.Dispatcher.InvokeAsync(() => { Stop(); Exited?.Invoke(); });
            }
        }

        // ================= SEAMLESS BORDERLESS DOCKING =================

        private static HashSet<IntPtr> SnapshotVisibleWindows()
        {
            var set = new HashSet<IntPtr>();
            EnumWindows((hWnd, _) =>
            {
                if (IsWindowVisible(hWnd)) set.Add(hWnd);
                return true;
            }, IntPtr.Zero);
            return set;
        }

        private IntPtr FindGameWindow(int launchedPid, string titleHint, HashSet<IntPtr> existingWindows)
        {
            IntPtr byPid = IntPtr.Zero, byTitle = IntPtr.Zero;
            int bestArea = 0;

            EnumWindows((hWnd, _) =>
            {
                if (!IsWindowVisible(hWnd)) return true;
                if (!GetWindowRect(hWnd, out RECT r)) return true;
                int w = r.Right - r.Left, h = r.Bottom - r.Top;
                if (w < 160 || h < 120) return true;

                GetWindowThreadProcessId(hWnd, out uint pid);
                if (pid == (uint)launchedPid)
                {
                    int area = w * h;
                    if (area > bestArea) { bestArea = area; byPid = hWnd; }
                    return true;
                }

                if (existingWindows.Count > 0 && !existingWindows.Contains(hWnd) && byTitle == IntPtr.Zero)
                {
                    var title = new StringBuilder(128);
                    GetWindowText(hWnd, title, title.Capacity);
                    if (title.ToString().Contains(titleHint, StringComparison.OrdinalIgnoreCase))
                        byTitle = hWnd;
                }
                return true;
            }, IntPtr.Zero);

            return byPid != IntPtr.Zero ? byPid : byTitle;
        }

        private void ApplySeamlessStyle(IntPtr hwnd)
        {
            IntPtr ownerHwnd = new WindowInteropHelper(_owner).Handle;

            ShowWindowAsync(hwnd, SW_HIDE);
            if (GetMenu(hwnd) != IntPtr.Zero)
            {
                SetMenu(hwnd, IntPtr.Zero);
                DrawMenuBar(hwnd);
            }

            long style = GetWindowLongPtrW(hwnd, GWL_STYLE).ToInt64();
            style &= ~(WS_CAPTION | WS_THICKFRAME | WS_MINIMIZEBOX | WS_MAXIMIZEBOX | WS_SYSMENU | WS_BORDER | WS_DLGFRAME);
            style |= WS_POPUP;
            SetWindowLongPtrW(hwnd, GWL_STYLE, new IntPtr(style));

            long exStyle = GetWindowLongPtrW(hwnd, GWL_EXSTYLE).ToInt64();
            exStyle &= ~(WS_EX_APPWINDOW | WS_EX_WINDOWEDGE | WS_EX_CLIENTEDGE | WS_EX_DLGMODALFRAME | WS_EX_STATICEDGE);
            exStyle |= WS_EX_TOOLWINDOW;
            SetWindowLongPtrW(hwnd, GWL_EXSTYLE, new IntPtr(exStyle));

            if (ownerHwnd != IntPtr.Zero)
                SetWindowLongPtrW(hwnd, GWLP_HWNDPARENT, ownerHwnd);

            try { int noRound = 1; DwmSetWindowAttribute(hwnd, 33, ref noRound, sizeof(int)); } catch { }
            _hidden = true;
        }

        private bool TryComputeViewportRect(out int winX, out int winY, out int winW, out int winH)
        {
            winX = winY = winW = winH = 0;
            if (!_viewport.IsVisible || _viewport.ActualWidth <= 40 || _viewport.ActualHeight <= 40)
                return false;

            try
            {
                Point tl = _viewport.PointToScreen(new Point(0, 0));
                Point br = _viewport.PointToScreen(new Point(_viewport.ActualWidth, _viewport.ActualHeight));
                winX = (int)Math.Round(tl.X);
                winY = (int)Math.Round(tl.Y);
                winW = Math.Max(120, (int)Math.Round(br.X - tl.X));
                winH = Math.Max(90, (int)Math.Round(br.Y - tl.Y));
                return true;
            }
            catch { return false; }
        }

        private bool TryComputeAndroidRect(out int x, out int y, out int w, out int h)
        {
            x = y = w = h = 0;
            if (!TryComputeViewportRect(out int vx, out int vy, out int vw, out int vh))
                return false;

            const double aspect = 720.0 / 1280.0;
            int fitH = vh;
            int fitW = (int)Math.Round(fitH * aspect);
            if (fitW > vw)
            {
                fitW = vw;
                fitH = Math.Max(120, (int)Math.Round(fitW / aspect));
            }
            x = vx + (vw - fitW) / 2;
            y = vy + (vh - fitH) / 2;
            w = fitW;
            h = fitH;
            return true;
        }

        public void SyncBounds(bool forceFrameChanged = false, bool activate = false)
        {
            if (_androidBooting || _hwnd == IntPtr.Zero || !IsWindow(_hwnd)) return;

            bool isAndroid = ActiveCoreId.Equals("android_standalone", StringComparison.OrdinalIgnoreCase);
            if (isAndroid) HideAllWindowsOfPid(_trackedPid, _hwnd);

            if (_owner.WindowState == WindowState.Minimized || !_owner.IsVisible || _shouldHide())
            {
                if (!_hidden) { ShowWindow(_hwnd, SW_HIDE); _hidden = true; }
                return;
            }

            int x, y, w, h;
            if (isAndroid)
            {
                if (!TryComputeAndroidRect(out x, out y, out w, out h)) return;

                IntPtr ownerHwnd = new WindowInteropHelper(_owner).Handle;
                bool ownerReset = ownerHwnd != IntPtr.Zero && GetWindowLongPtrW(_hwnd, GWLP_HWNDPARENT) != ownerHwnd;
                if (ownerReset)
                    SetWindowLongPtrW(_hwnd, GWLP_HWNDPARENT, ownerHwnd);

                bool differs = true;
                if (!forceFrameChanged && GetWindowRect(_hwnd, out RECT ar))
                    differs = Math.Abs(ar.Left - x) > 6 || Math.Abs(ar.Top - y) > 6 ||
                              Math.Abs((ar.Right - ar.Left) - w) > 6 || Math.Abs((ar.Bottom - ar.Top) - h) > 6;

                if (activate || ownerReset)
                {
                    SetWindowPos(_hwnd, HWND_TOP, x, y, w, h,
                        SWP_SHOWWINDOW | (activate ? 0u : SWP_NOACTIVATE) | (forceFrameChanged ? SWP_FRAMECHANGED : 0u));
                    ShowWindow(_hwnd, activate ? SW_SHOW : SW_SHOWNA);
                    _hidden = false;
                    if (activate) SetForegroundWindow(_hwnd);
                }
                else if (differs || forceFrameChanged)
                {
                    SetWindowPos(_hwnd, IntPtr.Zero, x, y, w, h,
                        SWP_NOZORDER | SWP_NOACTIVATE | SWP_ASYNCWINDOWPOS | (forceFrameChanged ? SWP_FRAMECHANGED : 0u));
                }

                if (_hidden || !IsWindowVisible(_hwnd))
                {
                    ShowWindow(_hwnd, SW_SHOWNA);
                    SetWindowPos(_hwnd, HWND_TOP, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW);
                    _hidden = false;
                }
                return;
            }

            if (!TryComputeViewportRect(out x, out y, out w, out h)) return;

            if (GetMenu(_hwnd) != IntPtr.Zero)
            {
                SetMenu(_hwnd, IntPtr.Zero);
                DrawMenuBar(_hwnd);
                forceFrameChanged = true;
            }

            long style = GetWindowLongPtrW(_hwnd, GWL_STYLE).ToInt64();
            if ((style & (WS_CAPTION | WS_THICKFRAME | WS_BORDER)) != 0)
            {
                style &= ~(WS_CAPTION | WS_THICKFRAME | WS_MINIMIZEBOX | WS_MAXIMIZEBOX | WS_SYSMENU | WS_BORDER | WS_DLGFRAME);
                style |= WS_POPUP;
                SetWindowLongPtrW(_hwnd, GWL_STYLE, new IntPtr(style));
                forceFrameChanged = true;
            }

            bool nonAndroidDiffers = true;
            if (!forceFrameChanged && GetWindowRect(_hwnd, out RECT r))
                nonAndroidDiffers = Math.Abs(r.Left - x) > 1 || Math.Abs(r.Top - y) > 1 || Math.Abs((r.Right - r.Left) - w) > 1 || Math.Abs((r.Bottom - r.Top) - h) > 1;

            if (nonAndroidDiffers || forceFrameChanged)
                SetWindowPos(_hwnd, IntPtr.Zero, x, y, w, h, SWP_NOZORDER | SWP_NOACTIVATE | SWP_ASYNCWINDOWPOS | (forceFrameChanged ? SWP_FRAMECHANGED : 0u));

            if (_hidden)
            {
                ShowWindowAsync(_hwnd, activate ? SW_SHOW : SW_SHOWNA);
                _hidden = false;
                if (activate) SetForegroundWindow(_hwnd);
            }
        }

        private void OnSyncTick()
        {
            if (!_isActive) { _syncTimer.Stop(); return; }
            if (_androidBooting) return;

            bool procRunning = false;
            try { procRunning = _process != null && !_process.HasExited; } catch { procRunning = false; }

            if (!_hidden && procRunning && !ActiveCoreId.Equals("android_standalone", StringComparison.OrdinalIgnoreCase) &&
                (_hwnd == IntPtr.Zero || !IsWindow(_hwnd) || !IsWindowVisible(_hwnd)))
            {
                IntPtr activeWin = FindGameWindow(_process!.Id, ActiveCoreId, new HashSet<IntPtr>());
                if (activeWin != IntPtr.Zero && activeWin != _hwnd && IsWindow(activeWin))
                {
                    _hwnd = activeWin;
                    GetWindowThreadProcessId(activeWin, out _trackedPid);
                    ApplySeamlessStyle(activeWin);
                    SyncBounds(forceFrameChanged: true, activate: true);
                    return;
                }
            }

            if (_hwnd == IntPtr.Zero || !IsWindow(_hwnd))
            {
                if (procRunning) return;

                _syncTimer.Stop();
                _hwnd = IntPtr.Zero;
                _trackedPid = 0;
                _isActive = false;
                ActiveCoreId = string.Empty;
                Exited?.Invoke();
                return;
            }

            SyncBounds();
        }

        private async Task DockWindowAsync(Process proc, int token, string titleHint, HashSet<IntPtr> existingWindows)
        {
            int pid;
            try { pid = proc.Id; } catch { pid = -1; }

            var sw = Stopwatch.StartNew();
            IntPtr hwnd = IntPtr.Zero;

            while (sw.ElapsedMilliseconds < 20000 && token == _launchToken)
            {
                hwnd = FindGameWindow(pid, titleHint, existingWindows);
                if (hwnd != IntPtr.Zero) break;

                bool exited = false;
                try { exited = proc.HasExited; } catch { exited = true; }
                if (exited && sw.ElapsedMilliseconds > 3000) break;

                await Task.Delay(25);
            }

            if (token != _launchToken) return;

            if (hwnd == IntPtr.Zero || !IsWindow(hwnd))
            {
                _isActive = false;
                ActiveCoreId = string.Empty;
                Exited?.Invoke();
                return;
            }

            _hwnd = hwnd;
            GetWindowThreadProcessId(hwnd, out _trackedPid);

            var layoutSw = Stopwatch.StartNew();
            while (layoutSw.ElapsedMilliseconds < 800 && (!_viewport.IsVisible || _viewport.ActualWidth <= 40 || _viewport.ActualHeight <= 40))
                await Task.Delay(15);

            if (token != _launchToken || !IsWindow(hwnd)) return;

            ApplySeamlessStyle(hwnd);
            SyncBounds(forceFrameChanged: true, activate: false);

            await Task.Delay(120);
            if (token != _launchToken || _hwnd != hwnd || !IsWindow(hwnd)) return;

            SyncBounds(forceFrameChanged: true, activate: true);
            _syncTimer.Start();

            foreach (int delayMs in new[] { 400, 1000, 2200 })
            {
                await Task.Delay(delayMs);
                if (token != _launchToken || _hwnd != hwnd || !IsWindow(hwnd)) return;
                SyncBounds(forceFrameChanged: true, activate: false);
                if (_trackedPid != 0) ProcessAudioHelper.SetProcessVolume(_trackedPid, _volume, _muted);
            }
        }

        // ================= AUDIO & SCREENSHOT =================

        public void SetAudio(float volume, bool muted)
        {
            _volume = Math.Clamp(volume, 0f, 1f);
            _muted = muted;
            if (_trackedPid != 0)
                ProcessAudioHelper.SetProcessVolume(_trackedPid, _volume, _muted);
        }

        public bool CaptureScreenshot(string filePath, out string error)
        {
            error = string.Empty;
            if (_hwnd == IntPtr.Zero || !IsWindow(_hwnd) || _hidden)
            { error = "Game window is not visible."; return false; }

            if (!GetWindowRect(_hwnd, out RECT r))
            { error = "Could not read game window bounds."; return false; }

            int w = r.Right - r.Left, h = r.Bottom - r.Top;
            if (w <= 0 || h <= 0) { error = "Invalid game window size."; return false; }

            IntPtr screenDc = IntPtr.Zero, memDc = IntPtr.Zero, hBmp = IntPtr.Zero, oldObj = IntPtr.Zero;
            try
            {
                screenDc = GetDC(IntPtr.Zero);
                memDc = CreateCompatibleDC(screenDc);
                hBmp = CreateCompatibleBitmap(screenDc, w, h);
                oldObj = SelectObject(memDc, hBmp);
                BitBlt(memDc, 0, 0, w, h, screenDc, r.Left, r.Top, SRCCOPY);

                var src = Imaging.CreateBitmapSourceFromHBitmap(hBmp, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                string? dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(src));
                using var fs = File.Create(filePath);
                encoder.Save(fs);
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
            finally
            {
                if (oldObj != IntPtr.Zero && memDc != IntPtr.Zero) SelectObject(memDc, oldObj);
                if (hBmp != IntPtr.Zero) DeleteObject(hBmp);
                if (memDc != IntPtr.Zero) DeleteDC(memDc);
                if (screenDc != IntPtr.Zero) ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        public void Stop()
        {
            _launchToken++;
            bool wasAndroid = ActiveCoreId.Equals("android_standalone", StringComparison.OrdinalIgnoreCase);
            bool saveSnapshot = wasAndroid && _androidBootCompleted;
            string runtimeRoot = _activeRuntimeRoot;
            string? activePkg = _activeAndroidPkg;

            _isActive = false;
            _androidBooting = false;
            _androidBootCompleted = false;
            ActiveCoreId = string.Empty;
            _activeRuntimeRoot = string.Empty;
            _activeAndroidPkg = null;
            _syncTimer.Stop();

            try { _androidCts?.Cancel(); _androidCts?.Dispose(); } catch { }
            _androidCts = null;

            IntPtr hwnd = _hwnd;
            uint pidToKill = _trackedPid;
            _hwnd = IntPtr.Zero;
            _trackedPid = 0;
            _hidden = false;

            if (hwnd != IntPtr.Zero && IsWindow(hwnd))
            {
                ShowWindow(hwnd, SW_HIDE);
                GetWindowThreadProcessId(hwnd, out uint winPid);
                if (winPid != 0) pidToKill = winPid;
            }

            var proc = _process;
            _process = null;

            if (wasAndroid && !string.IsNullOrWhiteSpace(runtimeRoot))
            {
                AndroidHost.ShutdownGracefully(runtimeRoot, proc, pidToKill, activePkg, saveSnapshot);
                try { proc?.Dispose(); } catch { }
                return;
            }

            if (pidToKill != 0 && pidToKill != (uint)Environment.ProcessId)
            {
                try
                {
                    using var p = Process.GetProcessById((int)pidToKill);
                    p.Kill(entireProcessTree: true);
                }
                catch { }
            }

            if (proc == null) return;
            try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { }
            finally { try { proc.Dispose(); } catch { } }
        }

        public void Dispose() => Stop();

        private static class ProcessAudioHelper
        {
            [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
            private class MMDeviceEnumerator { }

            [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            private interface IMMDeviceEnumerator
            {
                int NotImpl1();
                [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppDevice);
            }

            [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            private interface IMMDevice
            {
                [PreserveSig] int Activate(ref Guid iid, int dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
            }

            [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            private interface IAudioSessionManager2
            {
                int NotImpl1(); int NotImpl2();
                [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator SessionEnum);
            }

            [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            private interface IAudioSessionEnumerator
            {
                [PreserveSig] int GetCount(out int SessionCount);
                [PreserveSig] int GetSession(int SessionCount, out IAudioSessionControl2 Session);
            }

            [Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            private interface IAudioSessionControl2
            {
                int NotImpl0(); int NotImpl1(); int NotImpl2(); int NotImpl3();
                int NotImpl4(); int NotImpl5(); int NotImpl6(); int NotImpl7();
                int NotImpl8(); int NotImpl9(); int NotImpl10();
                [PreserveSig] int GetProcessId(out uint pRetVal);
            }

            [Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
            private interface ISimpleAudioVolume
            {
                [PreserveSig] int SetMasterVolume(float fLevel, ref Guid EventContext);
                [PreserveSig] int GetMasterVolume(out float pfLevel);
                [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid EventContext);
                [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);
            }

            public static void SetProcessVolume(uint targetPid, float volume, bool muted)
            {
                try
                {
                    var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
                    if (enumerator.GetDefaultAudioEndpoint(0, 1, out var device) != 0 || device == null) return;

                    Guid iid = typeof(IAudioSessionManager2).GUID;
                    if (device.Activate(ref iid, 23, IntPtr.Zero, out object mgrObj) != 0 || mgrObj is not IAudioSessionManager2 mgr) return;
                    if (mgr.GetSessionEnumerator(out var sessionEnum) != 0 || sessionEnum == null) return;

                    sessionEnum.GetCount(out int count);
                    Guid ctx = Guid.Empty;
                    for (int i = 0; i < count; i++)
                    {
                        if (sessionEnum.GetSession(i, out var ctrl) != 0 || ctrl == null) continue;
                        if (ctrl.GetProcessId(out uint pid) == 0 && pid == targetPid && ctrl is ISimpleAudioVolume sav)
                        {
                            sav.SetMasterVolume(Math.Clamp(volume, 0f, 1f), ref ctx);
                            sav.SetMute(muted, ref ctx);
                        }
                    }
                }
                catch { }
            }
        }
    }
}