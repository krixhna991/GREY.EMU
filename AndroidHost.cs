using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace GreyEmu
{
    internal static class AndroidHost
    {
        public const string AvdName = "grey_android";
        public const int EmulatorPort = 5554;
        public static string Serial { get; private set; } = $"emulator-{EmulatorPort}";

        private static readonly string[] BloatPackages =
        {
            "com.android.chrome",
            "com.google.android.youtube",
            "com.google.android.apps.maps",
            "com.google.android.apps.messaging",
            "com.google.android.apps.photos",
            "com.google.android.gm",
            "com.google.android.videos",
            "com.google.android.apps.tachyon",
            "com.google.android.calendar",
            "com.google.android.contacts",
            "com.google.android.apps.docs",
            "com.google.android.music",
            "com.google.android.googlequicksearchbox",
            "com.google.android.feedback",
            "com.google.android.partnersetup",
            "com.android.printspooler",
            "com.google.android.apps.wellbeing",
            "com.google.android.marvin.talkback",
            "com.android.dreams.basic",
            "com.android.wallpaper.livepicker",
            "com.google.android.setupwizard",
            "com.android.dialer",
            "com.android.deskclock",
            "com.android.gallery3d"
        };

        private const int WHvCapabilityCodeHypervisorPresent = 0;

        [DllImport("WinHvPlatform.dll", ExactSpelling = true)]
        private static extern int WHvGetCapability(
            int capabilityCode,
            out long capabilityBuffer,
            uint capabilityBufferSizeInBytes,
            out uint writtenSizeInBytes);

        public static string GetSdkRoot(string runtimeRootDir)
        {
            string primary = Path.Combine(runtimeRootDir, "android");
            if (File.Exists(Path.Combine(primary, "emulator", "emulator.exe")))
                return primary;

            string appLocal = Path.Combine(AppContext.BaseDirectory, "Runtime", "android");
            if (File.Exists(Path.Combine(appLocal, "emulator", "emulator.exe")))
                return appLocal;

            return primary;
        }

        public static string GetAdbPath(string runtimeRootDir) => Path.Combine(GetSdkRoot(runtimeRootDir), "platform-tools", "adb.exe");
        public static string GetEmulatorExePath(string runtimeRootDir) => Path.Combine(GetSdkRoot(runtimeRootDir), "emulator", "emulator.exe");
        public static string GetAvdDir(string runtimeRootDir) => Path.Combine(GetSdkRoot(runtimeRootDir), "avd", $"{AvdName}.avd");
        public static string GetScrcpyDir(string runtimeRootDir) => Path.Combine(GetSdkRoot(runtimeRootDir), "scrcpy");

        // ================= ANDROID INTERNET TOGGLE (DEFAULT: OFF = NO ADS + LESS LAG) =================

        private static string GetInternetPrefPath(string runtimeRootDir) =>
            Path.Combine(GetSdkRoot(runtimeRootDir), "android_internet.flag");

        public static bool IsInternetEnabled(string runtimeRootDir)
        {
            try
            {
                string p = GetInternetPrefPath(runtimeRootDir);
                if (!File.Exists(p)) return false; // Default OFF (ad-free & smoother)
                return File.ReadAllText(p).Trim().Equals("1", StringComparison.Ordinal);
            }
            catch { return false; }
        }

        public static void SaveInternetPreference(string runtimeRootDir, bool enabled)
        {
            try
            {
                Directory.CreateDirectory(GetSdkRoot(runtimeRootDir));
                File.WriteAllText(GetInternetPrefPath(runtimeRootDir), enabled ? "1" : "0");
            }
            catch { }
        }

        public static async Task ApplyInternetStateAsync(string runtimeRootDir, bool enabled, CancellationToken ct = default)
        {
            SaveInternetPreference(runtimeRootDir, enabled);
            if (FindQemuProcessId() == 0) return;

            string mode = enabled ? "enable" : "disable";
            await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "svc", "wifi", mode }, 3000, ct);
            await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "svc", "data", mode }, 3000, ct);
        }

        public static string? FindScrcpyExe(string runtimeRootDir)
        {
            string dir = GetScrcpyDir(runtimeRootDir);
            if (!Directory.Exists(dir)) return null;
            try
            {
                return Directory.EnumerateFiles(dir, "scrcpy.exe", SearchOption.AllDirectories).FirstOrDefault();
            }
            catch { return null; }
        }

        // ANDROID_COMING_SOON_GUARD
public static async Task<(bool Ok, string? ExePath, string Error)> EnsureScrcpyInstalledAsync(
            HttpClient http, string runtimeRootDir, Action<string>? onStatus, CancellationToken ct)
        {
            onStatus?.Invoke("Android: Coming Soon"); return (false, null, "Android: Coming Soon");
            string? existing = FindScrcpyExe(runtimeRootDir);
            if (!string.IsNullOrEmpty(existing))
                return (true, existing, string.Empty);

            string targetDir = GetScrcpyDir(runtimeRootDir);
            string tempZip = Path.Combine(Path.GetTempPath(), $"greyemu_scrcpy_{Guid.NewGuid():N}.zip");
            try
            {
                onStatus?.Invoke("Downloading Android display engine...");
                string? dlUrl = null;

                using (var req = new HttpRequestMessage(HttpMethod.Get, "https://api.github.com/repos/Genymobile/scrcpy/releases?per_page=5"))
                {
                    req.Headers.Accept.ParseAdd("application/vnd.github+json");
                    using var resp = await http.SendAsync(req, ct);
                    if (resp.IsSuccessStatusCode)
                    {
                        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
                        foreach (var rel in doc.RootElement.EnumerateArray())
                        {
                            if (rel.TryGetProperty("draft", out var d) && d.GetBoolean()) continue;
                            if (!rel.TryGetProperty("assets", out var assets)) continue;
                            foreach (var asset in assets.EnumerateArray())
                            {
                                string name = asset.GetProperty("name").GetString() ?? "";
                                if (name.StartsWith("scrcpy-win64-", StringComparison.OrdinalIgnoreCase) &&
                                    name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                                {
                                    dlUrl = asset.GetProperty("browser_download_url").GetString();
                                    break;
                                }
                            }
                            if (!string.IsNullOrEmpty(dlUrl)) break;
                        }
                    }
                }

                if (string.IsNullOrEmpty(dlUrl))
                    return (false, null, "Could not find scrcpy Windows release on GitHub.");

                bool ok = await StandaloneHost.DownloadFileWithProgressAsync(
                    http, dlUrl, tempZip, msg => onStatus?.Invoke(msg), null, "Display engine");
                if (!ok) return (false, null, "Failed to download Android display engine (scrcpy).");

                onStatus?.Invoke("Setting up display engine...");
                await Task.Run(() =>
                {
                    if (Directory.Exists(targetDir)) Directory.Delete(targetDir, true);
                    Directory.CreateDirectory(targetDir);
                    ZipFile.ExtractToDirectory(tempZip, targetDir, overwriteFiles: true);
                }, ct);

                string? exe = FindScrcpyExe(runtimeRootDir);
                return !string.IsNullOrEmpty(exe)
                    ? (true, exe, string.Empty)
                    : (false, null, "scrcpy.exe not found after extraction.");
            }
            catch (Exception ex)
            {
                return (false, null, $"scrcpy setup failed: {ex.Message}");
            }
            finally
            {
                try { if (File.Exists(tempZip)) File.Delete(tempZip); } catch { }
            }
        }

        // Stable headless renderer (fast Quick Boot + full 32-bit EGL compatibility)
        public static string ResolveCompatGpuMode(string runtimeRootDir) => "swiftshader_indirect";

        public static void ForceFallbackGpuMode() { }

        // ================= QUICK BOOT SNAPSHOT STATE =================

        private static string GetSnapshotTag(string gpuMode) => $"headless_480x848_1536m_v2_{gpuMode}";

        private static string GetSnapshotMarkerPath(string runtimeRootDir) =>
            Path.Combine(GetAvdDir(runtimeRootDir), "grey_boot_ok.flag");

        private static string GetSavingLockPath(string runtimeRootDir) =>
            Path.Combine(GetAvdDir(runtimeRootDir), "grey_saving.lock");

        public static bool HasCleanSnapshot(string runtimeRootDir, string gpuMode)
        {
            try
            {
                string markerPath = GetSnapshotMarkerPath(runtimeRootDir);
                string snapPb = Path.Combine(GetAvdDir(runtimeRootDir), "snapshots", "default_boot", "snapshot.pb");
                if (!File.Exists(markerPath) || !File.Exists(snapPb)) return false;
                return File.ReadAllText(markerPath).Trim().Equals(GetSnapshotTag(gpuMode), StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        public static void MarkSnapshotClean(string runtimeRootDir, string gpuMode)
        {
            try { File.WriteAllText(GetSnapshotMarkerPath(runtimeRootDir), GetSnapshotTag(gpuMode)); } catch { }
        }

        public static void ClearSnapshotMarker(string runtimeRootDir)
        {
            try
            {
                string p = GetSnapshotMarkerPath(runtimeRootDir);
                if (File.Exists(p)) File.Delete(p);
            }
            catch { }
        }

        private static void WaitForPendingSaveIfAny(string runtimeRootDir)
        {
            string lockPath = GetSavingLockPath(runtimeRootDir);
            if (!File.Exists(lockPath)) return;

            try
            {
                var sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < 18000 && File.Exists(lockPath))
                {
                    var age = DateTime.UtcNow - File.GetLastWriteTimeUtc(lockPath);
                    if (age.TotalSeconds > 25) break;
                    if (FindQemuProcessId() == 0 && sw.ElapsedMilliseconds > 800) break;
                    Thread.Sleep(200);
                }
            }
            catch { }

            try { if (File.Exists(lockPath)) File.Delete(lockPath); } catch { }
        }

        public static bool IsHypervisorEnabled()
        {
            try
            {
                int hr = WHvGetCapability(WHvCapabilityCodeHypervisorPresent, out long present, sizeof(long), out _);
                return hr == 0 && present != 0;
            }
            catch
            {
                return false;
            }
        }

        public static bool EnsureHypervisorReady(out string error)
        {
            error = string.Empty;
            if (IsHypervisorEnabled()) return true;

            var choice = MessageBox.Show(
                "Android emulation needs 'Windows Hypervisor Platform' enabled for hardware speed.\n\n" +
                "Open Windows Features now?\n(Tick 'Windows Hypervisor Platform', click OK, and restart your PC.)",
                "Windows Hypervisor Required - GREY.EMU",
                MessageBoxButton.YesNo,
                MessageBoxImage.Information);

            if (choice == MessageBoxResult.Yes)
            {
                try { Process.Start(new ProcessStartInfo("optionalfeatures.exe") { UseShellExecute = true }); } catch { }
            }

            error = "Enable 'Windows Hypervisor Platform' in Windows Features and restart PC to run Android games.";
            return false;
        }

        public static void ApplyPortableEnv(ProcessStartInfo psi, string runtimeRootDir)
        {
            string sdk = GetSdkRoot(runtimeRootDir);
            psi.Environment["ANDROID_HOME"] = sdk;
            psi.Environment["ANDROID_SDK_ROOT"] = sdk;
            psi.Environment["ANDROID_AVD_HOME"] = Path.Combine(sdk, "avd");
        }

        private static bool IsQemuProcessName(string name) =>
            name.StartsWith("qemu-system", StringComparison.OrdinalIgnoreCase);

        public static uint FindQemuProcessId()
        {
            try
            {
                var procs = Process.GetProcesses();
                try
                {
                    foreach (var p in procs)
                    {
                        try
                        {
                            if (IsQemuProcessName(p.ProcessName) && !p.HasExited)
                                return (uint)p.Id;
                        }
                        catch { }
                    }
                }
                finally
                {
                    foreach (var p in procs) p.Dispose();
                }
            }
            catch { }
            return 0;
        }

        public static void CleanupStaleInstancesAndLocks(string runtimeRootDir)
        {
            try
            {
                var procs = Process.GetProcesses();
                try
                {
                    foreach (var p in procs)
                    {
                        try
                        {
                            string n = p.ProcessName;
                            if (IsQemuProcessName(n) || n.Equals("emulator", StringComparison.OrdinalIgnoreCase))
                            {
                                p.Kill(entireProcessTree: true);
                                p.WaitForExit(1500);
                            }
                        }
                        catch { }
                    }
                }
                finally
                {
                    foreach (var p in procs) p.Dispose();
                }
            }
            catch { }

            try
            {
                string avdDir = GetAvdDir(runtimeRootDir);
                if (!Directory.Exists(avdDir)) return;
                foreach (string f in Directory.EnumerateFiles(avdDir, "*.lock"))
                    try { File.Delete(f); } catch { }
                foreach (string d in Directory.EnumerateDirectories(avdDir, "*.lock"))
                    try { Directory.Delete(d, true); } catch { }
            }
            catch { }
        }

        public static void EnsureGamingAvdConfig(string runtimeRootDir, string gpuMode = "swiftshader_indirect", bool cleanupRunning = true)
        {
            if (cleanupRunning)
            {
                WaitForPendingSaveIfAny(runtimeRootDir);
                CleanupStaleInstancesAndLocks(runtimeRootDir);
            }
            Serial = $"emulator-{EmulatorPort}";

            try
            {
                string cfgPath = Path.Combine(GetAvdDir(runtimeRootDir), "config.ini");
                if (!File.Exists(cfgPath)) return;

                var lines = File.ReadAllLines(cfgPath)
                    .Where(l => !l.TrimStart().StartsWith("hw.initialOrientation=", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                int cores = Math.Clamp(Environment.ProcessorCount / 2, 2, 4);
                var overrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    ["hw.ramSize"] = "1536",
                    ["vm.heapSize"] = "192",
                    ["hw.cpu.ncore"] = cores.ToString(),
                    ["hw.gpu.enabled"] = "yes",
                    ["hw.gpu.mode"] = gpuMode,
                    ["hw.lcd.width"] = "480",
                    ["hw.lcd.height"] = "848",
                    ["hw.lcd.density"] = "240",
                    ["hw.keyboard"] = "yes",
                    ["hw.audioInput"] = "no",
                    ["hw.sensors.proximity"] = "no",
                    ["hw.sensors.magnetic_field"] = "no",
                    ["hw.gps"] = "no",
                    ["hw.camera.back"] = "none",
                    ["hw.camera.front"] = "none",
                    ["disk.dataPartition.size"] = "4096M"
                };

                foreach (var kv in overrides)
                {
                    int idx = lines.FindIndex(l =>
                    {
                        int eq = l.IndexOf('=');
                        return eq > 0 && l[..eq].Trim().Equals(kv.Key, StringComparison.OrdinalIgnoreCase);
                    });
                    string line = $"{kv.Key}={kv.Value}";
                    if (idx >= 0) lines[idx] = line;
                    else lines.Add(line);
                }

                File.WriteAllLines(cfgPath, lines, new UTF8Encoding(false));
            }
            catch { }
        }

        // ================= SILENT INSTALL-TIME AUTO-SNAPSHOT (FIRST GAME = 3-8s) =================

        private static async Task WarmupInitialSnapshotAsync(string runtimeRootDir, Action<string> onStatus)
        {
            if (!IsHypervisorEnabled()) return;
            string gpuMode = ResolveCompatGpuMode(runtimeRootDir);
            if (HasCleanSnapshot(runtimeRootDir, gpuMode)) return;

            string emuExe = GetEmulatorExePath(runtimeRootDir);
            if (!File.Exists(emuExe)) return;

            onStatus("Optimizing Android for instant launch (~30s)...");
            EnsureGamingAvdConfig(runtimeRootDir, gpuMode, cleanupRunning: true);
            await EnsureAdbServerRunningAsync(runtimeRootDir);

            var psi = new ProcessStartInfo
            {
                FileName = emuExe,
                WorkingDirectory = Path.GetDirectoryName(emuExe) ?? GetSdkRoot(runtimeRootDir),
                UseShellExecute = false,
                CreateNoWindow = true
            };
            ApplyPortableEnv(psi, runtimeRootDir);
            psi.ArgumentList.Add("-avd");
            psi.ArgumentList.Add(AvdName);
            psi.ArgumentList.Add("-gpu");
            psi.ArgumentList.Add(gpuMode);
            psi.ArgumentList.Add("-feature");
            psi.ArgumentList.Add("-Vulkan");
            psi.ArgumentList.Add("-no-window");
            psi.ArgumentList.Add("-no-audio");
            psi.ArgumentList.Add("-no-boot-anim");
            psi.ArgumentList.Add("-no-metrics");
            psi.ArgumentList.Add("-no-snapshot-load");
            psi.ArgumentList.Add("-port");
            psi.ArgumentList.Add(EmulatorPort.ToString());

            using var proc = Process.Start(psi);
            if (proc == null) return;

            bool booted = await WaitForBootCompletedAsync(
                runtimeRootDir,
                proc,
                () => false,
                msg => onStatus($"Optimizing Android: {msg}"),
                CancellationToken.None);

            if (booted)
            {
                onStatus("Saving Quick Boot snapshot...");
                await DisableBackgroundBloatOnceAsync(runtimeRootDir, CancellationToken.None);
                await ApplyGameOnlySystemUiAsync(runtimeRootDir, CancellationToken.None);
                await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "am", "kill-all" }, 3000, CancellationToken.None);
                await Task.Run(() => ShutdownVmGracefully(runtimeRootDir, proc, gpuMode, saveSnapshot: true));
            }
            else
            {
                CleanupStaleInstancesAndLocks(runtimeRootDir);
            }
        }

        // ANDROID_COMING_SOON_GUARD
public static async Task<(bool Ok, string Status)> InstallRuntimeAsync(
            HttpClient http, string runtimeRootDir, Action<string> onStatus, Action<double?>? onProgress = null)
        {
            onStatus?.Invoke("Android: Coming Soon"); return (false, "Android: Coming Soon");
            string sdk = Path.Combine(runtimeRootDir, "android");
            string cmdRoot = Path.Combine(sdk, "cmdline-tools");
            string latestDir = Path.Combine(cmdRoot, "latest");
            string sdkBat = Path.Combine(latestDir, "bin", "sdkmanager.bat");
            string avdBat = Path.Combine(latestDir, "bin", "avdmanager.bat");
            string tempZip = Path.Combine(Path.GetTempPath(), $"greyemu_android_cmd_{Guid.NewGuid():N}.zip");
            string extractTmp = Path.Combine(cmdRoot, "_tmp");

            try
            {
                Directory.CreateDirectory(sdk);

                if (!File.Exists(sdkBat))
                {
                    onProgress?.Invoke(null);
                    onStatus("Fetching Android SDK Tools...");
                    string html = await http.GetStringAsync("https://developer.android.com/studio");
                    var m = Regex.Match(html, @"https://dl\.google\.com/android/repository/commandlinetools-win-[0-9]+_latest\.zip", RegexOptions.IgnoreCase);
                    string sdkUrl = m.Success ? m.Value : "https://dl.google.com/android/repository/commandlinetools-win-11076708_latest.zip";

                    bool dlOk = await StandaloneHost.DownloadFileWithProgressAsync(http, sdkUrl, tempZip, onStatus, onProgress, "Downloading SDK Tools");
                    if (!dlOk) return (false, "Download Failed");

                    onProgress?.Invoke(null);
                    onStatus("Extracting SDK Tools...");
                    await Task.Run(() =>
                    {
                        if (Directory.Exists(extractTmp)) Directory.Delete(extractTmp, true);
                        if (Directory.Exists(latestDir)) Directory.Delete(latestDir, true);
                        Directory.CreateDirectory(cmdRoot);
                        ZipFile.ExtractToDirectory(tempZip, extractTmp, overwriteFiles: true);
                        string inner = Path.Combine(extractTmp, "cmdline-tools");
                        Directory.Move(Directory.Exists(inner) ? inner : extractTmp, latestDir);
                        if (Directory.Exists(extractTmp)) Directory.Delete(extractTmp, true);
                    });
                }

                string? javaExe = null;
                foreach (string searchRoot in new[] { runtimeRootDir, Path.Combine(AppContext.BaseDirectory, "Runtime") })
                {
                    if (Directory.Exists(searchRoot))
                    {
                        javaExe = Directory.EnumerateFiles(searchRoot, "java.exe", SearchOption.AllDirectories).FirstOrDefault();
                        if (!string.IsNullOrEmpty(javaExe)) break;
                    }
                }

                void ApplyToolEnv(ProcessStartInfo psi)
                {
                    psi.Environment["ANDROID_HOME"] = sdk;
                    psi.Environment["ANDROID_SDK_ROOT"] = sdk;
                    psi.Environment["ANDROID_AVD_HOME"] = Path.Combine(sdk, "avd");
                    if (!string.IsNullOrEmpty(javaExe))
                    {
                        string binDir = Path.GetDirectoryName(javaExe)!;
                        string javaHome = Directory.GetParent(binDir)?.FullName ?? binDir;
                        psi.Environment["JAVA_HOME"] = javaHome;
                        psi.Environment["PATH"] = $"{binDir};{Environment.GetEnvironmentVariable("PATH")}";
                    }
                }

                if (!File.Exists(Path.Combine(sdk, "emulator", "emulator.exe")) ||
                    !File.Exists(Path.Combine(sdk, "platform-tools", "adb.exe")) ||
                    !Directory.Exists(Path.Combine(sdk, "system-images", "android-30", "google_apis", "x86")))
                {
                    onProgress?.Invoke(null);
                    onStatus("Downloading Android 11 Engine (~1.2 GB)...");
                    var psi = new ProcessStartInfo
                    {
                        FileName = sdkBat,
                        Arguments = $"--sdk_root=\"{sdk}\" \"platform-tools\" \"emulator\" \"system-images;android-30;google_apis;x86\"",
                        WorkingDirectory = Path.GetDirectoryName(sdkBat) ?? sdk,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardInput = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };
                    ApplyToolEnv(psi);

                    using var proc = Process.Start(psi);
                    if (proc == null) return (false, "SDK Manager Failed");
                    var outTask = proc.StandardOutput.ReadToEndAsync();
                    var errTask = proc.StandardError.ReadToEndAsync();
                    for (int i = 0; i < 40; i++) await proc.StandardInput.WriteLineAsync("y");
                    proc.StandardInput.Close();
                    await proc.WaitForExitAsync();
                    await Task.WhenAll(outTask, errTask);
                }

                string avdDir = Path.Combine(sdk, "avd", $"{AvdName}.avd");
                if (!Directory.Exists(avdDir))
                {
                    onProgress?.Invoke(null);
                    onStatus("Creating Android Device...");
                    Directory.CreateDirectory(Path.Combine(sdk, "avd"));
                    var avdPsi = new ProcessStartInfo
                    {
                        FileName = avdBat,
                        Arguments = $"create avd --force --name {AvdName} --package \"system-images;android-30;google_apis;x86\"",
                        WorkingDirectory = Path.GetDirectoryName(avdBat) ?? sdk,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardInput = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };
                    ApplyToolEnv(avdPsi);

                    using var avdProc = Process.Start(avdPsi);
                    if (avdProc == null) return (false, "AVD Creation Failed");
                    var outTask = avdProc.StandardOutput.ReadToEndAsync();
                    var errTask = avdProc.StandardError.ReadToEndAsync();
                    await avdProc.StandardInput.WriteLineAsync("no");
                    avdProc.StandardInput.Close();
                    await avdProc.WaitForExitAsync();
                    await Task.WhenAll(outTask, errTask);
                }

                EnsureGamingAvdConfig(runtimeRootDir, ResolveCompatGpuMode(runtimeRootDir), cleanupRunning: false);
                await EnsureScrcpyInstalledAsync(http, runtimeRootDir, onStatus, CancellationToken.None);

                bool ready = File.Exists(Path.Combine(sdk, "emulator", "emulator.exe")) &&
                             File.Exists(Path.Combine(sdk, "platform-tools", "adb.exe")) &&
                             Directory.Exists(avdDir);

                if (ready)
                {
                    onProgress?.Invoke(null);
                    await WarmupInitialSnapshotAsync(runtimeRootDir, onStatus);
                }

                return ready ? (true, "Installed") : (false, "Android Setup Failed");
            }
            catch
            {
                return (false, "Android Download Failed");
            }
            finally
            {
                try { if (File.Exists(tempZip)) File.Delete(tempZip); } catch { }
                try { if (Directory.Exists(extractTmp)) Directory.Delete(extractTmp, true); } catch { }
            }
        }

        // ================= ADB HELPERS =================

        public static async Task EnsureAdbServerRunningAsync(string runtimeRootDir, CancellationToken ct = default)
        {
            string adb = GetAdbPath(runtimeRootDir);
            if (!File.Exists(adb)) return;

            var psi = new ProcessStartInfo
            {
                FileName = adb,
                WorkingDirectory = Path.GetDirectoryName(adb) ?? GetSdkRoot(runtimeRootDir),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = false,
                RedirectStandardError = false
            };
            ApplyPortableEnv(psi, runtimeRootDir);
            psi.ArgumentList.Add("start-server");

            using var proc = new Process { StartInfo = psi };
            try
            {
                if (!proc.Start()) return;
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(10000);
                await proc.WaitForExitAsync(cts.Token);
            }
            catch { }
        }

        public static async Task<(int ExitCode, string StdOut, string StdErr)> RunAdbAsync(
            string runtimeRootDir, string[] args, int timeoutMs = 30000, CancellationToken ct = default)
        {
            string adb = GetAdbPath(runtimeRootDir);
            if (!File.Exists(adb)) return (-1, string.Empty, "adb.exe not found");

            var psi = new ProcessStartInfo
            {
                FileName = adb,
                WorkingDirectory = Path.GetDirectoryName(adb) ?? GetSdkRoot(runtimeRootDir),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            ApplyPortableEnv(psi, runtimeRootDir);
            foreach (string a in args) psi.ArgumentList.Add(a);

            using var proc = new Process { StartInfo = psi };
            try
            {
                if (!proc.Start()) return (-1, string.Empty, "Failed to start adb");

                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(timeoutMs);

                var outTask = proc.StandardOutput.ReadToEndAsync(cts.Token);
                var errTask = proc.StandardError.ReadToEndAsync(cts.Token);

                try
                {
                    await proc.WaitForExitAsync(cts.Token);
                }
                catch
                {
                    try { proc.Kill(entireProcessTree: true); } catch { }
                    return (-1, string.Empty, "ADB timed out");
                }

                string stdout = string.Empty, stderr = string.Empty;
                try
                {
                    using var drainCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    drainCts.CancelAfter(1500);
                    stdout = (await outTask.WaitAsync(drainCts.Token)).Trim();
                    stderr = (await errTask.WaitAsync(drainCts.Token)).Trim();
                }
                catch { }

                return (proc.ExitCode, stdout, stderr);
            }
            catch (Exception ex)
            {
                return (-1, string.Empty, ex.Message);
            }
        }

        private static async Task<string> ProbeEmulatorStateAsync(string runtimeRootDir, CancellationToken ct)
        {
            var (code, stdout, _) = await RunAdbAsync(runtimeRootDir, new[] { "devices" }, 4000, ct);
            if (code != 0 || string.IsNullOrWhiteSpace(stdout)) return "not_found";

            foreach (string raw in stdout.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = raw.Trim();
                if (!line.StartsWith("emulator-", StringComparison.OrdinalIgnoreCase)) continue;
                var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                {
                    Serial = parts[0];
                    return parts[1].ToLowerInvariant();
                }
            }
            return "not_found";
        }

        public static async Task<bool> WaitForBootCompletedAsync(
            string runtimeRootDir, Process emuProc, Func<bool> isCancelled, Action<string>? onStatus, CancellationToken ct)
        {
            var sw = Stopwatch.StartNew();
            long nextToastMs = 3000;
            string stage = "Starting Android VM";

            while (sw.ElapsedMilliseconds < 150000 && !isCancelled() && !ct.IsCancellationRequested)
            {
                bool exited = false;
                try { exited = emuProc.HasExited; } catch { exited = true; }
                if (exited && FindQemuProcessId() == 0) return false;

                string state = await ProbeEmulatorStateAsync(runtimeRootDir, ct);
                if (state == "device")
                {
                    stage = "Booting Android OS";
                    var (code, stdout, _) = await RunAdbAsync(
                        runtimeRootDir,
                        new[] { "-s", Serial, "shell", "getprop", "sys.boot_completed" },
                        3000,
                        ct);

                    if (code == 0 && stdout.Trim() == "1")
                    {
                        stage = "Preparing Android services";
                        var (pmCode, pmOut, _) = await RunAdbAsync(
                            runtimeRootDir,
                            new[] { "-s", Serial, "shell", "pm", "path", "android" },
                            4000,
                            ct);
                        if (pmCode == 0 && pmOut.Contains("package:", StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
                else if (state == "offline")
                {
                    stage = "Android connecting";
                }
                else
                {
                    stage = "Starting Android VM";
                }

                if (sw.ElapsedMilliseconds >= nextToastMs)
                {
                    int secs = (int)sw.Elapsed.TotalSeconds;
                    onStatus?.Invoke($"{stage} ({secs}s)...");
                    nextToastMs = sw.ElapsedMilliseconds + 3000;
                }

                await Task.Delay(350, ct);
            }

            return false;
        }

        public static async Task ApplyGameOnlySystemUiAsync(string runtimeRootDir, CancellationToken ct)
        {
            await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "wm", "dismiss-keyguard" }, 4000, ct);
            await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "settings", "put", "global", "policy_control", "immersive.full=*" }, 4000, ct);
            await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "settings", "put", "system", "accelerometer_rotation", "1" }, 4000, ct);
            await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "settings", "put", "global", "heads_up_notifications_enabled", "0" }, 4000, ct);
            await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "settings", "put", "global", "window_animation_scale", "0" }, 3000, ct);
            await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "settings", "put", "global", "transition_animation_scale", "0" }, 3000, ct);
            await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "settings", "put", "global", "animator_duration_scale", "0" }, 3000, ct);
            await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "settings", "put", "global", "activity_manager_constants", "max_cached_processes=4" }, 3000, ct);
            await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "cmd", "media_session", "volume", "--stream", "3", "--set", "11" }, 2500, ct);
            await ApplyInternetStateAsync(runtimeRootDir, IsInternetEnabled(runtimeRootDir), ct);
        }

        public static async Task DisableBackgroundBloatOnceAsync(string runtimeRootDir, CancellationToken ct)
        {
            string flagPath = Path.Combine(GetAvdDir(runtimeRootDir), "grey_debloated_v3.flag");
            if (File.Exists(flagPath)) return;

            foreach (string pkg in BloatPackages)
            {
                if (ct.IsCancellationRequested) return;
                await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "pm", "disable-user", "--user", "0", pkg }, 2500, ct);
            }

            try { File.WriteAllText(flagPath, "1"); } catch { }
        }

        // ================= INSTANT PAUSE / RESUME (CLEAN AUDIO DRAIN + RAM TRIM) =================

        public static async Task<bool> TryResumeWarmVmAsync(string runtimeRootDir, Process? vmProc, CancellationToken ct)
        {
            bool alive = false;
            try { if (vmProc != null && !vmProc.HasExited) alive = true; } catch { }
            if (!alive && FindQemuProcessId() != 0) alive = true;
            if (!alive) return false;

            await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "emu", "avd", "resume" }, 3000, ct);
            await Task.Delay(150, ct);

            string state = await ProbeEmulatorStateAsync(runtimeRootDir, ct);
            if (state != "device") return false;

            var (code, stdout, _) = await RunAdbAsync(
                runtimeRootDir,
                new[] { "-s", Serial, "shell", "getprop", "sys.boot_completed" },
                3000,
                ct);

            if (code == 0 && stdout.Trim() == "1")
            {
                await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "cmd", "media_session", "volume", "--stream", "3", "--set", "11" }, 2500, ct);
                await ApplyInternetStateAsync(runtimeRootDir, IsInternetEnabled(runtimeRootDir), ct);
                return true;
            }
            return false;
        }

        public static async Task PauseWarmVmAsync(string runtimeRootDir, string? activePkg)
        {
            try
            {
                // 1. Force-stop active game and trim cached background apps to free RAM
                if (!string.IsNullOrWhiteSpace(activePkg))
                    await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "am", "force-stop", activePkg }, 2500);

                await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "am", "kill-all" }, 2500);

                // 2. Mute Android media stream & let QEMU audio buffer drain cleanly
                await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "cmd", "media_session", "volume", "--stream", "3", "--set", "0" }, 2000);
                await Task.Delay(250);

                // 3. Pause VM (0% CPU, zero glitch audio)
                await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "emu", "avd", "pause" }, 2500);
            }
            catch { }
        }

        // ================= APK / XAPK INSTALL & GAME LAUNCH =================

        // ANDROID_COMING_SOON_GUARD
public static async Task<(bool Ok, string? PackageName, string Error)> InstallAndLaunchPackageAsync(
            string runtimeRootDir, string packageFilePath, Action<string>? onStatus, CancellationToken ct)
        {
            onStatus?.Invoke("Android: Coming Soon"); return (false, null, "Android: Coming Soon");
            string ext = Path.GetExtension(packageFilePath).ToLowerInvariant();
            string? pkgName = ext == ".xapk"
                ? TryReadPackageNameFromXapk(packageFilePath)
                : TryReadPackageNameFromApk(packageFilePath);

            bool alreadyInstalled = false;
            if (!string.IsNullOrWhiteSpace(pkgName) && IsCachedAndUnchanged(runtimeRootDir, packageFilePath, pkgName))
            {
                var (chkCode, chkOut, _) = await RunAdbAsync(
                    runtimeRootDir, new[] { "-s", Serial, "shell", "pm", "path", pkgName }, 6000, ct);
                alreadyInstalled = chkCode == 0 && chkOut.Contains("package:", StringComparison.OrdinalIgnoreCase);
            }

            if (!alreadyInstalled)
            {
                onStatus?.Invoke("Installing Android game...");

                HashSet<string>? beforePkgs = null;
                if (string.IsNullOrWhiteSpace(pkgName))
                    beforePkgs = await ListThirdPartyPackagesAsync(runtimeRootDir, ct);

                bool installed;
                string installErr;
                if (ext == ".xapk")
                    (installed, installErr) = await InstallXapkAsync(runtimeRootDir, packageFilePath, pkgName, ct);
                else
                    (installed, installErr) = await InstallApkAsync(runtimeRootDir, packageFilePath, ct);

                if (!installed)
                    return (false, null, string.IsNullOrWhiteSpace(installErr) ? "APK install failed." : installErr);

                if (string.IsNullOrWhiteSpace(pkgName) && beforePkgs != null)
                {
                    var afterPkgs = await ListThirdPartyPackagesAsync(runtimeRootDir, ct);
                    pkgName = afterPkgs.Except(beforePkgs, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
                }

                if (!string.IsNullOrWhiteSpace(pkgName))
                    SaveInstalledCache(runtimeRootDir, packageFilePath, pkgName);
            }

            if (string.IsNullOrWhiteSpace(pkgName))
                return (false, null, "Could not detect Android package name from APK.");

            onStatus?.Invoke("Launching game...");

            var (resCode, resOut, _) = await RunAdbAsync(
                runtimeRootDir,
                new[] { "-s", Serial, "shell", "cmd", "package", "resolve-activity", "--brief", pkgName },
                8000,
                ct);

            string? component = null;
            if (resCode == 0)
            {
                component = resOut
                    .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(l => l.Trim())
                    .LastOrDefault(l => l.Contains('/') && !l.StartsWith("No activity", StringComparison.OrdinalIgnoreCase));
            }

            bool launched = false;
            if (!string.IsNullOrWhiteSpace(component))
            {
                var (amCode, amOut, amErr) = await RunAdbAsync(
                    runtimeRootDir,
                    new[] { "-s", Serial, "shell", "am", "start", "-W", "-S", "-n", component },
                    15000,
                    ct);
                launched = amCode == 0 && !amOut.Contains("Error:", StringComparison.OrdinalIgnoreCase) && !amErr.Contains("Error:", StringComparison.OrdinalIgnoreCase);
            }

            if (!launched)
            {
                var (mCode, mOut, _) = await RunAdbAsync(
                    runtimeRootDir,
                    new[] { "-s", Serial, "shell", "monkey", "-p", pkgName, "-c", "android.intent.category.LAUNCHER", "1" },
                    12000,
                    ct);
                launched = mCode == 0 && !mOut.Contains("No activities found", StringComparison.OrdinalIgnoreCase);
            }

            if (!launched)
                return (false, pkgName, $"Installed '{pkgName}', but could not start its launcher activity.");

            return (true, pkgName, string.Empty);
        }

        private static async Task<(bool Ok, string Error)> InstallApkAsync(string runtimeRootDir, string apkPath, CancellationToken ct)
        {
            var (code, stdout, stderr) = await RunAdbAsync(
                runtimeRootDir,
                new[] { "-s", Serial, "install", "-r", "-g", apkPath },
                180000,
                ct);
            bool ok = code == 0 || stdout.Contains("Success", StringComparison.OrdinalIgnoreCase);
            return (ok, ok ? string.Empty : $"{stdout} {stderr}".Trim());
        }

        private static async Task<(bool Ok, string Error)> InstallXapkAsync(
            string runtimeRootDir, string xapkPath, string? pkgHint, CancellationToken ct)
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"greyemu_xapk_{Guid.NewGuid():N}");
            try
            {
                Directory.CreateDirectory(tempDir);
                await Task.Run(() => ZipFile.ExtractToDirectory(xapkPath, tempDir, overwriteFiles: true), ct);

                var apks = Directory.EnumerateFiles(tempDir, "*.apk", SearchOption.AllDirectories).ToList();
                if (apks.Count == 0) return (false, "No .apk files found inside .xapk archive.");

                var args = new List<string> { "-s", Serial, apks.Count > 1 ? "install-multiple" : "install", "-r", "-g" };
                args.AddRange(apks);

                var (code, stdout, stderr) = await RunAdbAsync(runtimeRootDir, args.ToArray(), 240000, ct);
                bool ok = code == 0 || stdout.Contains("Success", StringComparison.OrdinalIgnoreCase);
                if (!ok) return (false, $"{stdout} {stderr}".Trim());

                var obbs = Directory.EnumerateFiles(tempDir, "*.obb", SearchOption.AllDirectories).ToList();
                foreach (string obb in obbs)
                {
                    string parentName = Path.GetFileName(Path.GetDirectoryName(obb) ?? string.Empty);
                    string targetPkg = parentName.Contains('.') ? parentName : (pkgHint ?? string.Empty);
                    if (string.IsNullOrWhiteSpace(targetPkg)) continue;

                    string remoteDir = $"/sdcard/Android/obb/{targetPkg}";
                    await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "mkdir", "-p", remoteDir }, 8000, ct);
                    await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "push", obb, $"{remoteDir}/{Path.GetFileName(obb)}" }, 240000, ct);
                }

                return (true, string.Empty);
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }

        private static async Task<HashSet<string>> ListThirdPartyPackagesAsync(string runtimeRootDir, CancellationToken ct)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var (code, stdout, _) = await RunAdbAsync(runtimeRootDir, new[] { "-s", Serial, "shell", "pm", "list", "packages", "-3" }, 10000, ct);
            if (code != 0) return set;

            foreach (string raw in stdout.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = raw.Trim();
                if (line.StartsWith("package:", StringComparison.OrdinalIgnoreCase))
                    set.Add(line["package:".Length..].Trim());
            }
            return set;
        }

        // ================= STRICT GAME-ONLY WATCHDOG & SAFE QUICK-BOOT SHUTDOWN =================

        public static async Task<bool> IsGameInForegroundAsync(string runtimeRootDir, string gamePackage, CancellationToken ct)
        {
            var (code, stdout, _) = await RunAdbAsync(
                runtimeRootDir,
                new[] { "-s", Serial, "shell", "dumpsys", "window" },
                4000,
                ct);
            if (code != 0 || string.IsNullOrWhiteSpace(stdout)) return true;

            var lines = stdout.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            string focusLine = lines.FirstOrDefault(l => l.Contains("mCurrentFocus", StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
            string appLine = lines.FirstOrDefault(l => l.Contains("mFocusedApp", StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
            string combined = $"{focusLine} {appLine}";

            if (string.IsNullOrWhiteSpace(combined) ||
                (focusLine.Contains("=null", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(appLine)))
                return true;

            if (combined.Contains(gamePackage, StringComparison.OrdinalIgnoreCase))
                return true;

            if (combined.Contains("permissioncontroller", StringComparison.OrdinalIgnoreCase) ||
                combined.Contains("packageinstaller", StringComparison.OrdinalIgnoreCase) ||
                combined.Contains("com.google.android.gms", StringComparison.OrdinalIgnoreCase) ||
                combined.Contains("com.google.android.play.games", StringComparison.OrdinalIgnoreCase) ||
                combined.Contains("Application Error", StringComparison.OrdinalIgnoreCase))
                return true;

            return false;
        }

        public static void LaunchDetachedShutdown(string runtimeRootDir, string? activePkg, string gpuMode, bool saveSnapshot)
        {
            string sdk = GetSdkRoot(runtimeRootDir);
            string avdHome = Path.Combine(sdk, "avd");
            string avdDir = GetAvdDir(runtimeRootDir);
            string adb = GetAdbPath(runtimeRootDir);
            string flagPath = GetSnapshotMarkerPath(runtimeRootDir);
            string savingLock = GetSavingLockPath(runtimeRootDir);
            string snapDir = Path.Combine(avdDir, "snapshots", "default_boot");
            string snapPb = Path.Combine(snapDir, "snapshot.pb");
            string snapTag = GetSnapshotTag(gpuMode);
            string serial = Serial;
            static string Esc(string s) => s.Replace("'", "''");

            if (saveSnapshot && File.Exists(adb))
            {
                try { File.WriteAllText(savingLock, DateTime.UtcNow.Ticks.ToString()); } catch { }
            }

            string forceStopLine = string.IsNullOrWhiteSpace(activePkg)
                ? string.Empty
                : $"& '{Esc(adb)}' -s '{Esc(serial)}' shell am force-stop '{Esc(activePkg)}' 2>$null | Out-Null";

            string script = saveSnapshot && File.Exists(adb)
                ? $@"
try {{
    $env:ANDROID_HOME = '{Esc(sdk)}'
    $env:ANDROID_SDK_ROOT = '{Esc(sdk)}'
    $env:ANDROID_AVD_HOME = '{Esc(avdHome)}'
    Start-Sleep -Milliseconds 400
    $beforeTicks = if (Test-Path '{Esc(snapPb)}') {{ (Get-Item '{Esc(snapPb)}').LastWriteTimeUtc.Ticks }} else {{ 0 }}
    & '{Esc(adb)}' -s '{Esc(serial)}' emu avd resume 2>$null | Out-Null
    Start-Sleep -Milliseconds 250
    {forceStopLine}
    & '{Esc(adb)}' -s '{Esc(serial)}' shell am kill-all 2>$null | Out-Null
    & '{Esc(adb)}' -s '{Esc(serial)}' emu kill 2>$null | Out-Null
    $done = $false
    for ($i = 0; $i -lt 100; $i++) {{
        if (-not (Get-Process -Name 'qemu-system*' -ErrorAction SilentlyContinue)) {{ $done = $true; break }}
        Start-Sleep -Milliseconds 200
    }}
    $afterTicks = if (Test-Path '{Esc(snapPb)}') {{ (Get-Item '{Esc(snapPb)}').LastWriteTimeUtc.Ticks }} else {{ 0 }}
    if ($done -and $afterTicks -gt $beforeTicks) {{
        [IO.File]::WriteAllText('{Esc(flagPath)}', '{Esc(snapTag)}')
    }} else {{
        Get-Process -Name 'qemu-system*','emulator' -ErrorAction SilentlyContinue | Stop-Process -Force
        Remove-Item '{Esc(snapDir)}','{Esc(flagPath)}','{Esc(avdDir)}\*.lock' -Recurse -Force -ErrorAction SilentlyContinue
    }}
}} finally {{
    Remove-Item '{Esc(savingLock)}' -Force -ErrorAction SilentlyContinue
}}
"
                : $@"
Get-Process -Name 'qemu-system*','emulator' -ErrorAction SilentlyContinue | Stop-Process -Force
Remove-Item '{Esc(savingLock)}','{Esc(avdDir)}\*.lock' -Recurse -Force -ErrorAction SilentlyContinue
";

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                psi.ArgumentList.Add("-NoProfile");
                psi.ArgumentList.Add("-WindowStyle");
                psi.ArgumentList.Add("Hidden");
                psi.ArgumentList.Add("-EncodedCommand");
                psi.ArgumentList.Add(Convert.ToBase64String(Encoding.Unicode.GetBytes(script)));
                using var _ = Process.Start(psi);
            }
            catch
            {
                try { if (File.Exists(savingLock)) File.Delete(savingLock); } catch { }
                CleanupStaleInstancesAndLocks(runtimeRootDir);
            }
        }

        public static void ShutdownVmGracefully(string runtimeRootDir, Process? vmProc, string gpuMode, bool saveSnapshot)
        {
            string adb = GetAdbPath(runtimeRootDir);
            string snapPb = Path.Combine(GetAvdDir(runtimeRootDir), "snapshots", "default_boot", "snapshot.pb");
            bool exitedCleanly = false;

            if (saveSnapshot && File.Exists(adb))
            {
                long beforeTicks = File.Exists(snapPb) ? File.GetLastWriteTimeUtc(snapPb).Ticks : 0;

                void RunQuickAdb(params string[] args)
                {
                    try
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = adb,
                            WorkingDirectory = Path.GetDirectoryName(adb) ?? GetSdkRoot(runtimeRootDir),
                            UseShellExecute = false,
                            CreateNoWindow = true
                        };
                        ApplyPortableEnv(psi, runtimeRootDir);
                        foreach (string a in args) psi.ArgumentList.Add(a);
                        using var p = Process.Start(psi);
                        p?.WaitForExit(1500);
                    }
                    catch { }
                }

                RunQuickAdb("-s", Serial, "emu", "avd", "resume");
                Thread.Sleep(250);
                RunQuickAdb("-s", Serial, "emu", "kill");

                var sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < 18000)
                {
                    bool alive = FindQemuProcessId() != 0;
                    if (!alive)
                    {
                        try { if (vmProc != null && !vmProc.HasExited) alive = true; } catch { }
                    }
                    if (!alive)
                    {
                        exitedCleanly = true;
                        break;
                    }
                    Thread.Sleep(150);
                }

                long afterTicks = File.Exists(snapPb) ? File.GetLastWriteTimeUtc(snapPb).Ticks : 0;
                if (exitedCleanly && afterTicks > beforeTicks)
                {
                    MarkSnapshotClean(runtimeRootDir, gpuMode);
                    return;
                }

                ClearSnapshotMarker(runtimeRootDir);
            }

            if (vmProc != null)
            {
                try { if (!vmProc.HasExited) vmProc.Kill(entireProcessTree: true); } catch { }
            }
            CleanupStaleInstancesAndLocks(runtimeRootDir);
        }

        // ================= INSTALL CACHE =================

        private sealed record CachedApkRecord(string PackageName, long FileSize, long LastWriteUtcTicks);

        private static string GetCacheFilePath(string runtimeRootDir) =>
            Path.Combine(GetSdkRoot(runtimeRootDir), "installed_apks.json");

        private static bool IsCachedAndUnchanged(string runtimeRootDir, string filePath, string packageName)
        {
            try
            {
                string cachePath = GetCacheFilePath(runtimeRootDir);
                if (!File.Exists(cachePath)) return false;
                var fi = new FileInfo(filePath);
                if (!fi.Exists) return false;

                var map = JsonSerializer.Deserialize<Dictionary<string, CachedApkRecord>>(File.ReadAllText(cachePath));
                if (map != null && map.TryGetValue(Path.GetFullPath(filePath), out var rec))
                {
                    return rec.PackageName.Equals(packageName, StringComparison.OrdinalIgnoreCase) &&
                           rec.FileSize == fi.Length &&
                           rec.LastWriteUtcTicks == fi.LastWriteTimeUtc.Ticks;
                }
            }
            catch { }
            return false;
        }

        private static void SaveInstalledCache(string runtimeRootDir, string filePath, string packageName)
        {
            try
            {
                var fi = new FileInfo(filePath);
                if (!fi.Exists) return;
                string cachePath = GetCacheFilePath(runtimeRootDir);
                Dictionary<string, CachedApkRecord> map;
                try
                {
                    map = File.Exists(cachePath)
                        ? (JsonSerializer.Deserialize<Dictionary<string, CachedApkRecord>>(File.ReadAllText(cachePath)) ?? new(StringComparer.OrdinalIgnoreCase))
                        : new(StringComparer.OrdinalIgnoreCase);
                }
                catch { map = new(StringComparer.OrdinalIgnoreCase); }

                map[Path.GetFullPath(filePath)] = new CachedApkRecord(packageName, fi.Length, fi.LastWriteTimeUtc.Ticks);
                File.WriteAllText(cachePath, JsonSerializer.Serialize(map), new UTF8Encoding(false));
            }
            catch { }
        }

        // ================= PURE-C# APK / XAPK PACKAGE NAME PARSER =================

        public static string? TryReadPackageNameFromXapk(string xapkPath)
        {
            try
            {
                using var zip = ZipFile.OpenRead(xapkPath);
                var manifest = zip.GetEntry("manifest.json");
                if (manifest != null)
                {
                    using var sr = new StreamReader(manifest.Open(), Encoding.UTF8);
                    using var doc = JsonDocument.Parse(sr.ReadToEnd());
                    if (doc.RootElement.TryGetProperty("package_name", out var p))
                    {
                        string? name = p.GetString();
                        if (!string.IsNullOrWhiteSpace(name)) return name.Trim();
                    }
                }
            }
            catch { }
            return null;
        }

        public static string? TryReadPackageNameFromApk(string apkPath)
        {
            try
            {
                using var zip = ZipFile.OpenRead(apkPath);
                var entry = zip.GetEntry("AndroidManifest.xml");
                if (entry == null) return null;

                using var ms = new MemoryStream();
                using (var s = entry.Open()) s.CopyTo(ms);
                return ParsePackageFromBinaryAxml(ms.ToArray());
            }
            catch { return null; }
        }

        private static string? ParsePackageFromBinaryAxml(byte[] data)
        {
            if (data.Length < 16 || BitConverter.ToUInt16(data, 0) != 0x0003) return null;

            string[]? strings = null;
            int pos = BitConverter.ToUInt16(data, 2);

            while (pos + 8 <= data.Length)
            {
                ushort type = BitConverter.ToUInt16(data, pos);
                ushort hdrSize = BitConverter.ToUInt16(data, pos + 2);
                int chunkSize = BitConverter.ToInt32(data, pos + 4);
                if (chunkSize < 8 || pos + chunkSize > data.Length) break;

                if (type == 0x0001)
                {
                    int strCount = BitConverter.ToInt32(data, pos + 8);
                    uint flags = BitConverter.ToUInt32(data, pos + 16);
                    int stringsStart = BitConverter.ToInt32(data, pos + 20);
                    bool isUtf8 = (flags & 0x100) != 0;

                    strings = new string[strCount];
                    for (int i = 0; i < strCount; i++)
                    {
                        int offIdx = pos + hdrSize + (i * 4);
                        if (offIdx + 4 > pos + chunkSize) break;
                        int strPos = pos + stringsStart + BitConverter.ToInt32(data, offIdx);
                        if (strPos < 0 || strPos >= data.Length) { strings[i] = string.Empty; continue; }

                        if (isUtf8)
                        {
                            int p = strPos;
                            if (p < data.Length && (data[p++] & 0x80) != 0) p++;
                            if (p >= data.Length) { strings[i] = string.Empty; continue; }
                            int byteLen = data[p++];
                            if ((byteLen & 0x80) != 0 && p < data.Length)
                                byteLen = ((byteLen & 0x7F) << 8) | data[p++];
                            strings[i] = (p + byteLen <= data.Length)
                                ? Encoding.UTF8.GetString(data, p, byteLen)
                                : string.Empty;
                        }
                        else
                        {
                            int p = strPos;
                            if (p + 2 > data.Length) { strings[i] = string.Empty; continue; }
                            int charLen = BitConverter.ToUInt16(data, p);
                            p += 2;
                            if ((charLen & 0x8000) != 0 && p + 2 <= data.Length)
                            {
                                charLen = ((charLen & 0x7FFF) << 16) | BitConverter.ToUInt16(data, p);
                                p += 2;
                            }
                            int byteLen = charLen * 2;
                            strings[i] = (p + byteLen <= data.Length)
                                ? Encoding.Unicode.GetString(data, p, byteLen)
                                : string.Empty;
                        }
                    }
                }
                else if (type == 0x0102 && strings != null)
                {
                    int b = pos + hdrSize;
                    if (b + 20 <= pos + chunkSize)
                    {
                        int nameIdx = BitConverter.ToInt32(data, b + 4);
                        ushort attrStart = BitConverter.ToUInt16(data, b + 8);
                        ushort attrSize = BitConverter.ToUInt16(data, b + 10);
                        ushort attrCount = BitConverter.ToUInt16(data, b + 12);

                        if (nameIdx >= 0 && nameIdx < strings.Length && strings[nameIdx] == "manifest")
                        {
                            for (int a = 0; a < attrCount; a++)
                            {
                                int aOff = b + attrStart + (a * attrSize);
                                if (aOff + 20 > pos + chunkSize) break;
                                int aNameIdx = BitConverter.ToInt32(data, aOff + 4);
                                int aRawValIdx = BitConverter.ToInt32(data, aOff + 8);
                                byte valType = data[aOff + 15];
                                int valData = BitConverter.ToInt32(data, aOff + 16);

                                if (aNameIdx >= 0 && aNameIdx < strings.Length && strings[aNameIdx] == "package")
                                {
                                    if (aRawValIdx >= 0 && aRawValIdx < strings.Length && !string.IsNullOrWhiteSpace(strings[aRawValIdx]))
                                        return strings[aRawValIdx].Trim();
                                    if (valType == 0x03 && valData >= 0 && valData < strings.Length && !string.IsNullOrWhiteSpace(strings[valData]))
                                        return strings[valData].Trim();
                                }
                            }
                        }
                    }
                }

                pos += chunkSize;
            }

            return null;
        }
    }
}
