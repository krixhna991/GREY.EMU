using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace GreyEmu
{
    public sealed class J2meHost : IDisposable
    {
        public static readonly string[] Resolutions =
        {
            "128x128", "128x160", "120x160", "160x128", "176x208", "176x220",
            "208x208", "208x320", "220x176", "240x260", "240x320", "240x400",
            "240x432", "240x440", "320x240", "320x320", "320x480", "352x416",
            "360x640", "345x800", "480x640", "480x800", "640x480"
        };

        public static readonly string[] PhoneLayouts = { "Standard", "Nokia", "Siemens", "Motorola" };
        public static readonly string[] FpsOptions = { "Auto", "60", "30", "15" };
        public static readonly string[] PointerOptions = { "Touch", "Mouse", "None" };

        // FreeJ2ME-Plus names Num1..9 after PC Numpad layout (7-8-9 top, 1-2-3 bottom),
        // so Phone 1-2-3 map to input_Num7-8-9 and Phone 7-8-9 map to input_Num1-2-3.
        private static readonly Dictionary<string, int> PhoneAlignedNumConfCodes = new(StringComparer.OrdinalIgnoreCase)
        {
            ["input_Num0"] = 48, // Phone 0 -> '0'
            ["input_Num7"] = 49, // Phone 1 (Top-Left)  -> '1'
            ["input_Num8"] = 50, // Phone 2 (Top-Mid)   -> '2'
            ["input_Num9"] = 51, // Phone 3 (Top-Right) -> '3'
            ["input_Num4"] = 52, // Phone 4 (Mid-Left)  -> '4'
            ["input_Num5"] = 53, // Phone 5 (Center)    -> '5'
            ["input_Num6"] = 54, // Phone 6 (Mid-Right) -> '6'
            ["input_Num1"] = 55, // Phone 7 (Bot-Left)  -> '7'
            ["input_Num2"] = 56, // Phone 8 (Bot-Mid)   -> '8'
            ["input_Num3"] = 57  // Phone 9 (Bot-Right) -> '9'
        };

        private static readonly Dictionary<string, (string ConfKey, int DefaultVk)> KeypadMap = new(StringComparer.OrdinalIgnoreCase)
        {
            ["J:4"] = ("input_ArrowUp", 0x26),      // Up (38)
            ["J:5"] = ("input_ArrowDown", 0x28),    // Down (40)
            ["J:6"] = ("input_ArrowLeft", 0x25),    // Left (37)
            ["J:7"] = ("input_ArrowRight", 0x27),   // Right (39)
            ["J:8"] = ("input_Fire", 0x0D),         // Java VK_ENTER (10) -> Win32 VK_RETURN (0x0D)
            ["J:9"] = ("input_LeftSoft", 0x51),     // Q (81)
            ["J:1"] = ("input_RightSoft", 0x57),    // W (87)
            ["J:0"] = ("input_CLR", 0x41),          // A (65) - Back / Clear
            ["K:0"] = ("input_Num0", 0x30),         // Phone 0 -> '0' (48)
            ["K:1"] = ("input_Num7", 0x31),         // Phone 1 (Top-Left)  -> '1' (49)
            ["K:2"] = ("input_Num8", 0x32),         // Phone 2 (Top-Mid)   -> '2' (50)
            ["K:3"] = ("input_Num9", 0x33),         // Phone 3 (Top-Right) -> '3' (51)
            ["K:4"] = ("input_Num4", 0x34),         // Phone 4 (Mid-Left)  -> '4' (52)
            ["K:5"] = ("input_Num5", 0x35),         // Phone 5 (Center)    -> '5' (53)
            ["K:6"] = ("input_Num6", 0x36),         // Phone 6 (Mid-Right) -> '6' (54)
            ["K:7"] = ("input_Num1", 0x37),         // Phone 7 (Bot-Left)  -> '7' (55)
            ["K:8"] = ("input_Num2", 0x38),         // Phone 8 (Bot-Mid)   -> '8' (56)
            ["K:9"] = ("input_Num3", 0x39),         // Phone 9 (Bot-Right) -> '9' (57)
            ["K:10"] = ("input_Star", 0x45),        // E (69)
            ["K:11"] = ("input_Pound", 0x52)        // R (82)
        };

        private const int GWL_STYLE = -16, GWL_EXSTYLE = -20, GWLP_HWNDPARENT = -8;
        private const long WS_CAPTION = 0x00C00000L, WS_THICKFRAME = 0x00040000L, WS_MINIMIZEBOX = 0x00020000L;
        private const long WS_MAXIMIZEBOX = 0x00010000L, WS_SYSMENU = 0x00080000L, WS_BORDER = 0x00800000L;
        private const long WS_DLGFRAME = 0x00400000L, WS_POPUP = 0x80000000L;
        private const long WS_EX_APPWINDOW = 0x00040000L, WS_EX_TOOLWINDOW = 0x00000080L, WS_EX_WINDOWEDGE = 0x00000100L;
        private const long WS_EX_CLIENTEDGE = 0x00000200L, WS_EX_DLGMODALFRAME = 0x00000001L, WS_EX_STATICEDGE = 0x00020000L;
        private const uint SWP_NOZORDER = 0x0004, SWP_NOACTIVATE = 0x0010, SWP_FRAMECHANGED = 0x0020;
        private const int SW_HIDE = 0, SW_SHOW = 5, SW_SHOWNA = 8;
        private const uint WM_KEYDOWN = 0x0100, WM_KEYUP = 0x0101;
        private const int SRCCOPY = 0x00CC0020;

        private const uint INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const int VK_LBUTTON = 0x01;
        private const int VK_RBUTTON = 0x02;
        private const int SM_SWAPBUTTON = 23;
        private const long MinVirtualKeyHoldMs = 55;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }
        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion U;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
        [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
        [DllImport("user32.dll")] private static extern IntPtr GetWindowLongPtrW(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")] private static extern IntPtr SetWindowLongPtrW(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr hWndParent, IntPtr hWndChildAfter, string? lpszClass, string? lpszWindow);
        [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] private static extern uint MapVirtualKey(uint uCode, uint uMapType);
        [DllImport("user32.dll", SetLastError = true)] private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")] private static extern int GetSystemMetrics(int nIndex);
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
        private readonly FrameworkElement _clientSlot;
        private readonly Func<bool> _shouldHide;
        private readonly DispatcherTimer _syncTimer;
        private readonly DispatcherTimer _keyReleaseTimer;
        private readonly Dictionary<string, int> _activeKeyMap = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, long> _heldVirtualKeys = new();
        private readonly HashSet<int> _pendingVirtualKeys = new();

        private Process? _process;
        private IntPtr _hwnd = IntPtr.Zero;
        private uint _trackedPid;
        private bool _hidden;
        private volatile bool _isActive;
        private int _launchToken;
        private float _volume = 0.85f;
        private bool _muted;

        public event Action? Exited;
        public bool IsRunning => _isActive;

        public J2meHost(Window owner, FrameworkElement clientSlot, Func<bool> shouldHide)
        {
            _owner = owner;
            _clientSlot = clientSlot;
            _shouldHide = shouldHide;

            foreach (var kv in KeypadMap)
                _activeKeyMap[kv.Key] = kv.Value.DefaultVk;

            _syncTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
            _syncTimer.Tick += (_, _) => OnSyncTick();

            _keyReleaseTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            _keyReleaseTimer.Tick += (_, _) => OnKeyReleaseTick();
        }

        private static void EnsureTopRowNumericBindings(string systemDir)
        {
            try
            {
                string confDir = Path.Combine(systemDir, "freej2me_system");
                string confPath = Path.Combine(confDir, "freej2me.conf");

                if (!File.Exists(confPath))
                {
                    Directory.CreateDirectory(confDir);
                    File.WriteAllLines(confPath, new[]
                    {
                        "input_ArrowDown:40",
                        "input_ArrowLeft:37",
                        "input_ArrowRight:39",
                        "input_ArrowUp:38",
                        "input_CLR:65",
                        "input_FastForward:32",
                        "input_Fire:10",
                        "input_HideRestore:90",
                        "input_LeftSoft:81",
                        "input_Num0:48",
                        "input_Num1:55",
                        "input_Num2:56",
                        "input_Num3:57",
                        "input_Num4:52",
                        "input_Num5:53",
                        "input_Num6:54",
                        "input_Num7:49",
                        "input_Num8:50",
                        "input_Num9:51",
                        "input_PauseResume:88",
                        "input_Pound:82",
                        "input_RightSoft:87",
                        "input_Screenshot:67",
                        "input_Star:69",
                        "logLevel:2",
                        "numsynths:4",
                        "sound:on",
                        "soundfont:Default",
                        "textfont:Default"
                    });
                    return;
                }

                string[] lines = File.ReadAllLines(confPath);
                bool modified = false;

                for (int i = 0; i < lines.Length; i++)
                {
                    string trimmed = lines[i].Trim();
                    if (!trimmed.StartsWith("input_Num", StringComparison.OrdinalIgnoreCase)) continue;

                    int colon = trimmed.IndexOf(':');
                    if (colon <= 9) continue;

                    string key = trimmed[..colon].Trim();
                    if (!PhoneAlignedNumConfCodes.TryGetValue(key, out int desiredCode)) continue;

                    string digitPart = key[9..];
                    if (digitPart.Length != 1 || digitPart[0] < '0' || digitPart[0] > '9') continue;
                    int digit = digitPart[0] - '0';

                    string valStr = trimmed[(colon + 1)..].Trim();
                    if (!int.TryParse(valStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int currentCode)) continue;

                    // Migrate default Numpad bindings (96..105) or un-swapped top-row bindings (48+digit)
                    // to phone-aligned top-row keys so 1-2-3 are top row and 7-8-9 are bottom row.
                    if (currentCode != desiredCode &&
                        ((currentCode >= 96 && currentCode <= 105) || currentCode == 48 + digit))
                    {
                        lines[i] = $"{key}:{desiredCode}";
                        modified = true;
                    }
                }

                if (modified)
                    File.WriteAllLines(confPath, lines);
            }
            catch { }
        }

        private void LoadKeyMapFromConfig(string systemDir)
        {
            _activeKeyMap.Clear();
            foreach (var kv in KeypadMap)
                _activeKeyMap[kv.Key] = kv.Value.DefaultVk;

            try
            {
                string confPath = Path.Combine(systemDir, "freej2me_system", "freej2me.conf");
                if (!File.Exists(confPath)) return;

                var confValues = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (string rawLine in File.ReadLines(confPath))
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith('#')) continue;
                    int colon = line.IndexOf(':');
                    if (colon <= 0) continue;

                    string key = line[..colon].Trim();
                    string valStr = line[(colon + 1)..].Trim();
                    if (int.TryParse(valStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int javaCode))
                        confValues[key] = javaCode;
                }

                foreach (var kv in KeypadMap)
                {
                    if (confValues.TryGetValue(kv.Value.ConfKey, out int javaCode))
                    {
                        int vk = JavaKeyCodeToWinVk(javaCode);
                        if (vk > 0 && vk < 0xFF)
                            _activeKeyMap[kv.Key] = vk;
                    }
                }
            }
            catch { }
        }

        private static int JavaKeyCodeToWinVk(int javaCode) => javaCode switch
        {
            10 => 0x0D,  // Java VK_ENTER -> Win32 VK_RETURN
            16 => 0x10,  // VK_SHIFT
            17 => 0x11,  // VK_CONTROL
            18 => 0x12,  // VK_ALT
            127 => 0x2E, // VK_DELETE
            155 => 0x2D, // VK_INSERT
            _ => javaCode
        };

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
            { error = "J2ME game window is not visible."; return false; }

            if (!GetWindowRect(_hwnd, out RECT r))
            { error = "Could not read J2ME window bounds."; return false; }

            int w = r.Right - r.Left;
            int h = r.Bottom - r.Top;
            if (w <= 0 || h <= 0) { error = "Invalid J2ME window size."; return false; }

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

        public static string? FindStandaloneJar(string systemDir)
        {
            foreach (var name in new[] { "freej2me_plus.jar", "freej2me.jar" })
            {
                string p = Path.Combine(systemDir, name);
                if (File.Exists(p)) return p;
            }
            return null;
        }

        public static string? FindJavaBinDir(string runtimeJreDir)
        {
            try
            {
                if (Directory.Exists(runtimeJreDir))
                {
                    var p = Directory.EnumerateFiles(runtimeJreDir, "java.exe", SearchOption.AllDirectories).FirstOrDefault();
                    if (!string.IsNullOrEmpty(p)) return Path.GetDirectoryName(p);
                }
                string? pathEnv = Environment.GetEnvironmentVariable("PATH");
                if (!string.IsNullOrEmpty(pathEnv))
                    foreach (var dir in pathEnv.Split(';', StringSplitOptions.RemoveEmptyEntries))
                        try { if (File.Exists(Path.Combine(dir.Trim(), "java.exe"))) return dir.Trim(); } catch { }
            }
            catch { }
            return null;
        }

        public static string? FindJavaExe(string runtimeJreDir, bool preferWindowless)
        {
            string? binDir = FindJavaBinDir(runtimeJreDir);
            if (string.IsNullOrEmpty(binDir)) return null;
            string[] order = preferWindowless ? new[] { "javaw.exe", "java.exe" } : new[] { "java.exe", "javaw.exe" };
            foreach (var exe in order)
            {
                string c = Path.Combine(binDir, exe);
                if (File.Exists(c)) return c;
            }
            return null;
        }

        public static (string Resolution, bool AutoDetected, string PhoneLayout, string? IconEntryPath) InspectJar(string jarPath)
        {
            string? detectedRes = null;
            string phoneLayout = "Standard";
            string? iconEntry = null;

            try
            {
                using var archive = ZipFile.OpenRead(jarPath);
                var manifest = archive.Entries.FirstOrDefault(e => e.FullName.Equals("META-INF/MANIFEST.MF", StringComparison.OrdinalIgnoreCase));
                if (manifest != null)
                {
                    using var sr = new StreamReader(manifest.Open(), Encoding.UTF8, true);
                    var lines = new List<string>();
                    string? raw;
                    while ((raw = sr.ReadLine()) != null)
                    {
                        if (raw.StartsWith(" ") && lines.Count > 0) lines[^1] += raw.TrimStart();
                        else lines.Add(raw);
                    }

                    int mw = 0, mh = 0;
                    foreach (var line in lines)
                    {
                        int colon = line.IndexOf(':');
                        if (colon <= 0) continue;
                        string key = line[..colon].Trim();
                        string val = line[(colon + 1)..].Trim();

                        if (key.StartsWith("Nokia-", StringComparison.OrdinalIgnoreCase)) phoneLayout = "Nokia";
                        else if (key.StartsWith("Siemens-", StringComparison.OrdinalIgnoreCase)) phoneLayout = "Siemens";
                        else if (key.StartsWith("Motorola-", StringComparison.OrdinalIgnoreCase)) phoneLayout = "Motorola";

                        if (detectedRes == null &&
                            (key.Contains("Display-Size", StringComparison.OrdinalIgnoreCase) ||
                             key.Contains("ScreenSize", StringComparison.OrdinalIgnoreCase) ||
                             key.Contains("Screen-Size", StringComparison.OrdinalIgnoreCase) ||
                             key.Contains("Canvas-Size", StringComparison.OrdinalIgnoreCase)))
                        {
                            var m = Regex.Match(val, @"(\d{3})\s*[,xX×*]\s*(\d{3})");
                            if (m.Success) detectedRes = $"{m.Groups[1].Value}x{m.Groups[2].Value}";
                        }
                        else if (key.Equals("ScreenWidth", StringComparison.OrdinalIgnoreCase) && int.TryParse(val, out int w)) mw = w;
                        else if (key.Equals("ScreenHeight", StringComparison.OrdinalIgnoreCase) && int.TryParse(val, out int h)) mh = h;
                        else if (key.Equals("MIDlet-Icon", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(val)) iconEntry = val.Trim().TrimStart('/');
                        else if (iconEntry == null && key.Equals("MIDlet-1", StringComparison.OrdinalIgnoreCase))
                        {
                            var parts = val.Split(',');
                            if (parts.Length >= 2 && !string.IsNullOrWhiteSpace(parts[1])) iconEntry = parts[1].Trim().TrimStart('/');
                        }
                    }
                    if (detectedRes == null && mw >= 120 && mh >= 120) detectedRes = $"{mw}x{mh}";
                }
            }
            catch { }

            if (detectedRes == null)
            {
                string fname = Path.GetFileNameWithoutExtension(jarPath);
                var m = Regex.Match(fname, @"(?<!\d)(\d{3})\s*[xX×*]\s*(\d{3})(?!\d)");
                if (m.Success) detectedRes = $"{m.Groups[1].Value}x{m.Groups[2].Value}";
                if (fname.Contains("nokia", StringComparison.OrdinalIgnoreCase) || fname.Contains("s40", StringComparison.OrdinalIgnoreCase) || fname.Contains("s60", StringComparison.OrdinalIgnoreCase))
                    phoneLayout = "Nokia";
            }

            if (detectedRes != null)
            {
                string? exact = Resolutions.FirstOrDefault(r => r.Equals(detectedRes, StringComparison.OrdinalIgnoreCase));
                return (exact ?? detectedRes, true, phoneLayout, iconEntry);
            }
            return ("240x320", false, phoneLayout, iconEntry);
        }

        private static (int Width, int Height) ParseResolution(string? res, bool rotate)
        {
            int w = 240, h = 320;
            if (!string.IsNullOrWhiteSpace(res))
            {
                var m = Regex.Match(res, @"(\d{2,4})\s*[xX×*]\s*(\d{2,4})");
                if (m.Success && int.TryParse(m.Groups[1].Value, out int pw) && int.TryParse(m.Groups[2].Value, out int ph))
                {
                    w = Math.Clamp(pw, 96, 1280);
                    h = Math.Clamp(ph, 96, 1280);
                }
            }
            return rotate ? (h, w) : (w, h);
        }

        public static (double ClientW, double ClientH) ComputeWin7ClientSize(
            double viewportW, double viewportH, string? resolution, bool rotate, bool keypadOpen)
        {
            var (gw, gh) = ParseResolution(resolution, rotate);
            double aspect = (double)gw / Math.Max(1, gh);

            double rightReserve = keypadOpen ? 236.0 : 0.0;
            double outerPad = 14.0;
            double aeroChromeW = 16.0;
            double aeroChromeH = 38.0;
            double menuBarH = 24.0;

            double maxClientW = Math.Max(140.0, viewportW - rightReserve - outerPad * 2 - aeroChromeW);
            double maxClientH = Math.Max(160.0, viewportH - outerPad * 2 - aeroChromeH);
            double maxCanvasH = Math.Max(100.0, maxClientH - menuBarH);

            double canvasH = Math.Min(maxCanvasH, maxClientW / aspect);
            double canvasW = canvasH * aspect;

            return (Math.Round(canvasW), Math.Round(canvasH + menuBarH));
        }

        private static HashSet<IntPtr> SnapshotExistingAwtFrames()
        {
            var set = new HashSet<IntPtr>();
            EnumWindows((hWnd, _) =>
            {
                var cls = new StringBuilder(64);
                GetClassName(hWnd, cls, cls.Capacity);
                if (cls.ToString().Contains("SunAwtFrame", StringComparison.OrdinalIgnoreCase))
                    set.Add(hWnd);
                return true;
            }, IntPtr.Zero);
            return set;
        }

        public bool Start(string systemDir, string runtimeJreDir, string romPath, string resolution, bool rotate, out string error)
        {
            Stop();
            error = string.Empty;

            string? standaloneJar = FindStandaloneJar(systemDir);
            if (string.IsNullOrEmpty(standaloneJar)) { error = "FreeJ2ME-Plus engine is not installed. Click Download in Core Manager."; return false; }

            string? javaExe = FindJavaExe(runtimeJreDir, preferWindowless: true);
            if (string.IsNullOrEmpty(javaExe)) { error = "Java Runtime not found. Click Update on FreeJ2ME-Plus in Core Manager."; return false; }

            EnsureTopRowNumericBindings(systemDir);
            LoadKeyMapFromConfig(systemDir);

            var (w, h) = ParseResolution(resolution, rotate);
            int maxDim = Math.Max(w, h);
            int scale = maxDim <= 220 ? 3 : (maxDim <= 440 ? 2 : 1);

            var existingFrames = SnapshotExistingAwtFrames();

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = javaExe,
                    WorkingDirectory = systemDir,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                psi.ArgumentList.Add("-jar");
                psi.ArgumentList.Add(standaloneJar);
                psi.ArgumentList.Add(new Uri(Path.GetFullPath(romPath)).AbsoluteUri);
                psi.ArgumentList.Add("0");
                psi.ArgumentList.Add(w.ToString(CultureInfo.InvariantCulture));
                psi.ArgumentList.Add(h.ToString(CultureInfo.InvariantCulture));
                psi.ArgumentList.Add(scale.ToString(CultureInfo.InvariantCulture));

                var proc = new Process { StartInfo = psi };
                if (!proc.Start()) { proc.Dispose(); error = "Failed to start Java Virtual Machine for J2ME."; return false; }

                int token = ++_launchToken;
                _process = proc;
                _isActive = true;
                _ = DockWindowAsync(proc, token, existingFrames);
                return true;
            }
            catch (Exception ex) { error = $"Failed to launch FreeJ2ME-Plus:\n{ex.Message}"; return false; }
        }

        private IntPtr FindNewJ2meWindow(int launchedPid, HashSet<IntPtr> existingFrames)
        {
            IntPtr byPid = IntPtr.Zero, byTitle = IntPtr.Zero, byNewAwt = IntPtr.Zero;

            EnumWindows((hWnd, _) =>
            {
                if (!IsWindowVisible(hWnd)) return true;

                GetWindowThreadProcessId(hWnd, out uint pid);
                var cls = new StringBuilder(128);
                GetClassName(hWnd, cls, cls.Capacity);
                if (!cls.ToString().Contains("SunAwtFrame", StringComparison.OrdinalIgnoreCase))
                    return true;

                if (pid == (uint)launchedPid) { byPid = hWnd; return false; }

                if (!existingFrames.Contains(hWnd))
                {
                    var title = new StringBuilder(128);
                    GetWindowText(hWnd, title, title.Capacity);
                    if (title.ToString().Contains("FreeJ2ME", StringComparison.OrdinalIgnoreCase)) byTitle = hWnd;
                    else if (byNewAwt == IntPtr.Zero) byNewAwt = hWnd;
                }
                return true;
            }, IntPtr.Zero);

            if (byPid != IntPtr.Zero) return byPid;
            if (byTitle != IntPtr.Zero) return byTitle;
            return byNewAwt;
        }

        private void ApplyBorderlessClientStyle(IntPtr hwnd)
        {
            IntPtr ownerHwnd = new WindowInteropHelper(_owner).Handle;

            ShowWindow(hwnd, SW_HIDE);

            long style = GetWindowLongPtrW(hwnd, GWL_STYLE).ToInt64();
            style &= ~(WS_CAPTION | WS_THICKFRAME | WS_MINIMIZEBOX | WS_MAXIMIZEBOX | WS_SYSMENU | WS_BORDER | WS_DLGFRAME);
            style |= WS_POPUP;
            SetWindowLongPtrW(hwnd, GWL_STYLE, new IntPtr(style));

            long exStyle = GetWindowLongPtrW(hwnd, GWL_EXSTYLE).ToInt64();
            exStyle &= ~(WS_EX_APPWINDOW | WS_EX_WINDOWEDGE | WS_EX_CLIENTEDGE | WS_EX_DLGMODALFRAME | WS_EX_STATICEDGE);
            exStyle |= WS_EX_TOOLWINDOW;
            SetWindowLongPtrW(hwnd, GWL_EXSTYLE, new IntPtr(exStyle));

            if (ownerHwnd != IntPtr.Zero) SetWindowLongPtrW(hwnd, GWLP_HWNDPARENT, ownerHwnd);

            try { int noRound = 1; DwmSetWindowAttribute(hwnd, 33, ref noRound, sizeof(int)); } catch { }
            _hidden = true;
        }

        private bool TryComputeClientSlotRect(out int winX, out int winY, out int winW, out int winH)
        {
            winX = winY = winW = winH = 0;
            if (!_clientSlot.IsVisible || _clientSlot.ActualWidth <= 20 || _clientSlot.ActualHeight <= 20)
                return false;

            try
            {
                Point tl = _clientSlot.PointToScreen(new Point(0, 0));
                Point br = _clientSlot.PointToScreen(new Point(_clientSlot.ActualWidth, _clientSlot.ActualHeight));

                winX = (int)Math.Round(tl.X);
                winY = (int)Math.Round(tl.Y);
                winW = Math.Max(64, (int)Math.Round(br.X - tl.X));
                winH = Math.Max(64, (int)Math.Round(br.Y - tl.Y));
                return true;
            }
            catch { return false; }
        }

        public void SyncBounds(bool forceFrameChanged = false, bool activate = false)
        {
            if (_hwnd == IntPtr.Zero || !IsWindow(_hwnd)) return;

            if (_owner.WindowState == WindowState.Minimized || !_owner.IsVisible || _shouldHide())
            {
                if (!_hidden) { ShowWindow(_hwnd, SW_HIDE); _hidden = true; }
                return;
            }

            if (!TryComputeClientSlotRect(out int x, out int y, out int w, out int h)) return;

            long style = GetWindowLongPtrW(_hwnd, GWL_STYLE).ToInt64();
            if ((style & (WS_CAPTION | WS_THICKFRAME | WS_BORDER)) != 0)
            {
                style &= ~(WS_CAPTION | WS_THICKFRAME | WS_MINIMIZEBOX | WS_MAXIMIZEBOX | WS_SYSMENU | WS_BORDER | WS_DLGFRAME);
                style |= WS_POPUP;
                SetWindowLongPtrW(_hwnd, GWL_STYLE, new IntPtr(style));
                forceFrameChanged = true;
            }

            bool differs = true;
            if (!forceFrameChanged && GetWindowRect(_hwnd, out RECT r))
                differs = Math.Abs(r.Left - x) > 1 || Math.Abs(r.Top - y) > 1 || Math.Abs((r.Right - r.Left) - w) > 1 || Math.Abs((r.Bottom - r.Top) - h) > 1;

            if (differs || forceFrameChanged)
                SetWindowPos(_hwnd, IntPtr.Zero, x, y, w, h, SWP_NOZORDER | SWP_NOACTIVATE | (forceFrameChanged ? SWP_FRAMECHANGED : 0u));

            if (_hidden)
            {
                ShowWindow(_hwnd, activate ? SW_SHOW : SW_SHOWNA);
                _hidden = false;
                if (activate) SetForegroundWindow(_hwnd);
            }
        }

        public void FocusWindow()
        {
            if (_hwnd != IntPtr.Zero && IsWindow(_hwnd) && !_hidden)
                SetForegroundWindow(_hwnd);
        }

        private void OnSyncTick()
        {
            if (!_isActive) { _syncTimer.Stop(); return; }

            if (_hwnd == IntPtr.Zero || !IsWindow(_hwnd))
            {
                ReleaseAllHeldKeys();
                _syncTimer.Stop();
                _hwnd = IntPtr.Zero;
                _trackedPid = 0;
                _isActive = false;
                Exited?.Invoke();
                return;
            }

            SyncBounds();
        }

        private async Task DockWindowAsync(Process proc, int token, HashSet<IntPtr> existingFrames)
        {
            int pid;
            try { pid = proc.Id; } catch { pid = -1; }

            var sw = Stopwatch.StartNew();
            IntPtr hwnd = IntPtr.Zero;

            while (sw.ElapsedMilliseconds < 15000 && token == _launchToken)
            {
                hwnd = FindNewJ2meWindow(pid, existingFrames);
                if (hwnd != IntPtr.Zero) break;

                bool procExited = false;
                try { procExited = proc.HasExited; } catch { procExited = true; }
                if (procExited && sw.ElapsedMilliseconds > 4500) break;

                await Task.Delay(20);
            }

            if (token != _launchToken) return;

            if (hwnd == IntPtr.Zero || !IsWindow(hwnd))
            {
                try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { }
                if (token == _launchToken && _isActive)
                {
                    _isActive = false;
                    Exited?.Invoke();
                }
                return;
            }

            _hwnd = hwnd;
            GetWindowThreadProcessId(hwnd, out _trackedPid);

            var layoutSw = Stopwatch.StartNew();
            while (layoutSw.ElapsedMilliseconds < 800 && (!_clientSlot.IsVisible || _clientSlot.ActualWidth <= 20 || _clientSlot.ActualHeight <= 20))
                await Task.Delay(15);

            if (token != _launchToken || !IsWindow(hwnd)) return;

            ApplyBorderlessClientStyle(hwnd);
            SyncBounds(forceFrameChanged: true, activate: false);

            await Task.Delay(90);
            if (token != _launchToken || _hwnd != hwnd || !IsWindow(hwnd)) return;

            SyncBounds(forceFrameChanged: true, activate: true);
            _syncTimer.Start();

            foreach (int delayMs in new[] { 250, 700, 1400 })
            {
                await Task.Delay(delayMs);
                if (token != _launchToken || _hwnd != hwnd || !IsWindow(hwnd)) return;
                SyncBounds(forceFrameChanged: true, activate: false);
                if (_trackedPid != 0) ProcessAudioHelper.SetProcessVolume(_trackedPid, _volume, _muted);
            }
        }

        private static bool IsPrimaryMouseButtonDown()
        {
            int primaryBtn = GetSystemMetrics(SM_SWAPBUTTON) != 0 ? VK_RBUTTON : VK_LBUTTON;
            return (GetAsyncKeyState(primaryBtn) & 0x8000) != 0;
        }

        private static bool IsExtendedVirtualKey(int vk) =>
            vk is 0x21 or 0x22 or 0x23 or 0x24 or 0x25 or 0x26 or 0x27 or 0x28 or 0x2D or 0x2E;

        private int MapTagToVirtualKey(string tag)
        {
            if (_activeKeyMap.TryGetValue(tag, out int vk)) return vk;
            return KeypadMap.TryGetValue(tag, out var def) ? def.DefaultVk : 0;
        }

        private void DispatchKeyToJ2me(int vk, bool pressed)
        {
            if (_hwnd == IntPtr.Zero || !IsWindow(_hwnd)) return;

            bool isExt = IsExtendedVirtualKey(vk);
            uint scan = MapVirtualKey((uint)vk, 0);

            if (GetForegroundWindow() == _hwnd)
            {
                var input = new INPUT
                {
                    type = INPUT_KEYBOARD,
                    U = new InputUnion
                    {
                        ki = new KEYBDINPUT
                        {
                            wVk = (ushort)vk,
                            wScan = (ushort)scan,
                            dwFlags = (isExt ? KEYEVENTF_EXTENDEDKEY : 0u) | (pressed ? 0u : KEYEVENTF_KEYUP),
                            time = 0,
                            dwExtraInfo = IntPtr.Zero
                        }
                    }
                };
                if (SendInput(1, new[] { input }, Marshal.SizeOf<INPUT>()) > 0)
                    return;
            }

            IntPtr target = FindWindowEx(_hwnd, IntPtr.Zero, "SunAwtCanvas", null);
            if (target == IntPtr.Zero) target = _hwnd;

            uint lParam = 1u | (scan << 16) | (isExt ? (1u << 24) : 0u);
            if (!pressed) lParam |= (1u << 30) | (1u << 31);

            PostMessage(target, pressed ? WM_KEYDOWN : WM_KEYUP, new IntPtr(vk), new IntPtr(unchecked((int)lParam)));
        }

        private async Task PressVirtualKeyAsync(int vk, int token)
        {
            if (!_pendingVirtualKeys.Add(vk)) return;

            try
            {
                if (_hwnd == IntPtr.Zero || !IsWindow(_hwnd) || _hidden) return;

                bool needsFocus = GetForegroundWindow() != _hwnd;
                if (needsFocus)
                {
                    SetForegroundWindow(_hwnd);
                    await Task.Delay(15);
                }

                if (token != _launchToken || !_isActive || _hwnd == IntPtr.Zero || !IsWindow(_hwnd) || _hidden)
                    return;

                if (GetForegroundWindow() != _hwnd)
                    SetForegroundWindow(_hwnd);

                DispatchKeyToJ2me(vk, pressed: true);
                _heldVirtualKeys[vk] = Environment.TickCount64;

                if (!_keyReleaseTimer.IsEnabled)
                    _keyReleaseTimer.Start();
            }
            finally
            {
                _pendingVirtualKeys.Remove(vk);
            }
        }

        private void OnKeyReleaseTick()
        {
            if (!_isActive || _hwnd == IntPtr.Zero || !IsWindow(_hwnd))
            {
                ReleaseAllHeldKeys();
                return;
            }

            if (_heldVirtualKeys.Count == 0)
            {
                if (_pendingVirtualKeys.Count == 0)
                    _keyReleaseTimer.Stop();
                return;
            }

            if (IsPrimaryMouseButtonDown()) return;

            long now = Environment.TickCount64;
            List<int>? toRelease = null;

            foreach (var kv in _heldVirtualKeys)
            {
                if (now - kv.Value >= MinVirtualKeyHoldMs)
                    (toRelease ??= new List<int>()).Add(kv.Key);
            }

            if (toRelease == null) return;

            foreach (int vk in toRelease)
            {
                _heldVirtualKeys.Remove(vk);
                DispatchKeyToJ2me(vk, pressed: false);
            }

            if (_heldVirtualKeys.Count == 0 && _pendingVirtualKeys.Count == 0)
                _keyReleaseTimer.Stop();
        }

        private void ReleaseAllHeldKeys()
        {
            _keyReleaseTimer.Stop();
            _pendingVirtualKeys.Clear();

            if (_heldVirtualKeys.Count == 0) return;

            var keys = _heldVirtualKeys.Keys.ToList();
            _heldVirtualKeys.Clear();

            foreach (int vk in keys)
                DispatchKeyToJ2me(vk, pressed: false);
        }

        public void SendVirtualKey(string tag, bool pressed)
        {
            if (!_isActive || _hwnd == IntPtr.Zero || !IsWindow(_hwnd) || _hidden) return;

            int vk = MapTagToVirtualKey(tag);
            if (vk == 0) return;

            if (pressed)
            {
                if (_heldVirtualKeys.ContainsKey(vk)) return;
                _ = PressVirtualKeyAsync(vk, _launchToken);
            }
            else
            {
                if (IsPrimaryMouseButtonDown()) return;

                if (_heldVirtualKeys.TryGetValue(vk, out long pressedAt) &&
                    Environment.TickCount64 - pressedAt >= MinVirtualKeyHoldMs)
                {
                    _heldVirtualKeys.Remove(vk);
                    DispatchKeyToJ2me(vk, pressed: false);
                    if (_heldVirtualKeys.Count == 0 && _pendingVirtualKeys.Count == 0)
                        _keyReleaseTimer.Stop();
                }
            }
        }

        public void Stop()
        {
            ReleaseAllHeldKeys();
            _launchToken++;
            _isActive = false;
            _syncTimer.Stop();

            IntPtr hwnd = _hwnd;
            uint pidToKill = _trackedPid;
            _hwnd = IntPtr.Zero;
            _trackedPid = 0;
            _hidden = false;

            if (hwnd != IntPtr.Zero && IsWindow(hwnd))
            {
                GetWindowThreadProcessId(hwnd, out uint winPid);
                if (winPid != 0) pidToKill = winPid;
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

            var proc = _process;
            _process = null;
            if (proc == null) return;
            try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { }
            finally { try { proc.Dispose(); } catch { } }
        }

        public void Dispose() => Stop();

        // ================= WINDOWS CORE AUDIO PER-PROCESS VOLUME SYNC =================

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
                int NotImpl1();
                int NotImpl2();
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