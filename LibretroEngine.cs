using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace GreyEmu
{
    public sealed class KeyBindingsConfig
    {
        public bool IsWasdPreset { get; set; }

        public int Up { get; set; }
        public int Down { get; set; }
        public int Left { get; set; }
        public int Right { get; set; }

        public int A { get; set; }
        public int B { get; set; }
        public int X { get; set; }
        public int Y { get; set; }

        public int L1 { get; set; }
        public int R1 { get; set; }
        public int L2 { get; set; }
        public int R2 { get; set; }
        public int L3 { get; set; }
        public int R3 { get; set; }

        public int Start { get; set; }
        public int Select { get; set; }

        public int RStickUp { get; set; }
        public int RStickDown { get; set; }
        public int RStickLeft { get; set; }
        public int RStickRight { get; set; }

        public int Num0 { get; set; }
        public int Num1 { get; set; }
        public int Num2 { get; set; }
        public int Num3 { get; set; }
        public int Num4 { get; set; }
        public int Num5 { get; set; }
        public int Num6 { get; set; }
        public int Num7 { get; set; }
        public int Num8 { get; set; }
        public int Num9 { get; set; }
        public int NumStar { get; set; }
        public int NumHash { get; set; }

        public int Pause { get; set; }
        public int QuickSave { get; set; }
        public int QuickLoad { get; set; }

        public static KeyBindingsConfig CreateDefaultDpad() => new()
        {
            IsWasdPreset = false,
            Up = 0x26, Down = 0x28, Left = 0x25, Right = 0x27,
            A = 0x5A, B = 0x58, X = 0x43, Y = 0x56,
            L1 = 0x41, R1 = 0x53, L2 = 0x51, R2 = 0x57, L3 = 0x44, R3 = 0x46,
            Start = 0x0D, Select = 0xA1,
            RStickUp = 0x49, RStickDown = 0x4B, RStickLeft = 0x4A, RStickRight = 0x4C,
            Num0 = 0x30, Num1 = 0x31, Num2 = 0x32, Num3 = 0x33, Num4 = 0x34,
            Num5 = 0x35, Num6 = 0x36, Num7 = 0x37, Num8 = 0x38, Num9 = 0x39,
            NumStar = 0xBD, NumHash = 0xBB,
            Pause = 0x50, QuickSave = 0x74, QuickLoad = 0x76
        };

        public static KeyBindingsConfig CreateDefaultWasd() => new()
        {
            IsWasdPreset = true,
            Up = 0x57, Down = 0x53, Left = 0x41, Right = 0x44,
            A = 0x4A, B = 0x4B, X = 0x55, Y = 0x49,
            L1 = 0x51, R1 = 0x45, L2 = 0x5A, R2 = 0x58, L3 = 0x43, R3 = 0x56,
            Start = 0x0D, Select = 0xA1,
            RStickUp = 0x26, RStickDown = 0x28, RStickLeft = 0x25, RStickRight = 0x27,
            Num0 = 0x30, Num1 = 0x31, Num2 = 0x32, Num3 = 0x33, Num4 = 0x34,
            Num5 = 0x35, Num6 = 0x36, Num7 = 0x37, Num8 = 0x38, Num9 = 0x39,
            NumStar = 0xBD, NumHash = 0xBB,
            Pause = 0x50, QuickSave = 0x74, QuickLoad = 0x76
        };

        public int GetByAction(string actionId) => actionId switch
        {
            "Up" => Up, "Down" => Down, "Left" => Left, "Right" => Right,
            "A" => A, "B" => B, "X" => X, "Y" => Y,
            "L1" => L1, "R1" => R1, "L2" => L2, "R2" => R2, "L3" => L3, "R3" => R3,
            "Start" => Start, "Select" => Select,
            "RStickUp" => RStickUp, "RStickDown" => RStickDown, "RStickLeft" => RStickLeft, "RStickRight" => RStickRight,
            "Num0" => Num0, "Num1" => Num1, "Num2" => Num2, "Num3" => Num3, "Num4" => Num4,
            "Num5" => Num5, "Num6" => Num6, "Num7" => Num7, "Num8" => Num8, "Num9" => Num9,
            "NumStar" => NumStar, "NumHash" => NumHash,
            "Pause" => Pause, "QuickSave" => QuickSave, "QuickLoad" => QuickLoad,
            _ => 0
        };

        public void SetByAction(string actionId, int vk)
        {
            switch (actionId)
            {
                case "Up": Up = vk; break;
                case "Down": Down = vk; break;
                case "Left": Left = vk; break;
                case "Right": Right = vk; break;
                case "A": A = vk; break;
                case "B": B = vk; break;
                case "X": X = vk; break;
                case "Y": Y = vk; break;
                case "L1": L1 = vk; break;
                case "R1": R1 = vk; break;
                case "L2": L2 = vk; break;
                case "R2": R2 = vk; break;
                case "L3": L3 = vk; break;
                case "R3": R3 = vk; break;
                case "Start": Start = vk; break;
                case "Select": Select = vk; break;
                case "RStickUp": RStickUp = vk; break;
                case "RStickDown": RStickDown = vk; break;
                case "RStickLeft": RStickLeft = vk; break;
                case "RStickRight": RStickRight = vk; break;
                case "Num0": Num0 = vk; break;
                case "Num1": Num1 = vk; break;
                case "Num2": Num2 = vk; break;
                case "Num3": Num3 = vk; break;
                case "Num4": Num4 = vk; break;
                case "Num5": Num5 = vk; break;
                case "Num6": Num6 = vk; break;
                case "Num7": Num7 = vk; break;
                case "Num8": Num8 = vk; break;
                case "Num9": Num9 = vk; break;
                case "NumStar": NumStar = vk; break;
                case "NumHash": NumHash = vk; break;
                case "Pause": Pause = vk; break;
                case "QuickSave": QuickSave = vk; break;
                case "QuickLoad": QuickLoad = vk; break;
            }
        }

        public static string FormatVirtualKey(int vk)
        {
            if (vk <= 0) return "None";
            return vk switch
            {
                0x26 => "Up Arrow",
                0x28 => "Down Arrow",
                0x25 => "Left Arrow",
                0x27 => "Right Arrow",
                0x0D => "Enter",
                0x20 => "Space",
                0x08 => "Backspace",
                0x09 => "Tab",
                0xA0 => "L-Shift",
                0xA1 => "R-Shift",
                0x10 => "Shift",
                0xA2 => "L-Ctrl",
                0xA3 => "R-Ctrl",
                0x11 => "Ctrl",
                0xA4 => "L-Alt",
                0xA5 => "R-Alt",
                0xBD => "-",
                0xBB => "=",
                0xDB => "[",
                0xDD => "]",
                0xBA => ";",
                0xDE => "'",
                0xBC => ",",
                0xBE => ".",
                0xBF => "/",
                0xDC => "\\",
                0x6A => "Num *",
                0x6F => "Num /",
                0x6B => "Num +",
                0x6D => "Num -",
                >= 0x30 and <= 0x39 => ((char)vk).ToString(),
                >= 0x60 and <= 0x69 => $"Num {vk - 0x60}",
                _ => KeyInterop.KeyFromVirtualKey(vk).ToString()
            };
        }
    }

    public sealed unsafe class LibretroEngine : IDisposable
    {
        private const uint RETRO_ENVIRONMENT_EXPERIMENTAL = 0x10000;
        private const uint RETRO_ENVIRONMENT_SET_ROTATION = 1;
        private const uint RETRO_ENVIRONMENT_GET_OVERSCAN = 2;
        private const uint RETRO_ENVIRONMENT_GET_CAN_DUPE = 3;
        private const uint RETRO_ENVIRONMENT_SET_MESSAGE = 6;
        private const uint RETRO_ENVIRONMENT_SET_PERFORMANCE_LEVEL = 8;
        private const uint RETRO_ENVIRONMENT_GET_SYSTEM_DIRECTORY = 9;
        private const uint RETRO_ENVIRONMENT_SET_PIXEL_FORMAT = 10;
        private const uint RETRO_ENVIRONMENT_SET_INPUT_DESCRIPTORS = 11;
        private const uint RETRO_ENVIRONMENT_SET_KEYBOARD_CALLBACK = 12;
        private const uint RETRO_ENVIRONMENT_SET_HW_RENDER = 14;
        private const uint RETRO_ENVIRONMENT_GET_VARIABLE = 15;
        private const uint RETRO_ENVIRONMENT_SET_VARIABLES = 16;
        private const uint RETRO_ENVIRONMENT_GET_VARIABLE_UPDATE = 17;
        private const uint RETRO_ENVIRONMENT_GET_LIBRETRO_PATH = 19;
        private const uint RETRO_ENVIRONMENT_GET_LOG_INTERFACE = 27;
        private const uint RETRO_ENVIRONMENT_GET_CORE_ASSETS_DIRECTORY = 30;
        private const uint RETRO_ENVIRONMENT_GET_SAVE_DIRECTORY = 31;
        private const uint RETRO_ENVIRONMENT_SET_SYSTEM_AV_INFO = 32;
        private const uint RETRO_ENVIRONMENT_SET_CONTROLLER_INFO = 35;
        private const uint RETRO_ENVIRONMENT_SET_GEOMETRY = 37;
        private const uint RETRO_ENVIRONMENT_GET_LANGUAGE = 39;
        private const uint RETRO_ENVIRONMENT_SET_SUPPORT_ACHIEVEMENTS = 42;
        private const uint RETRO_ENVIRONMENT_SET_SERIALIZATION_QUIRKS = 44;
        private const uint RETRO_ENVIRONMENT_GET_AUDIO_VIDEO_ENABLE = 47;
        private const uint RETRO_ENVIRONMENT_GET_FASTFORWARDING = 49 | RETRO_ENVIRONMENT_EXPERIMENTAL;
        private const uint RETRO_ENVIRONMENT_GET_INPUT_BITMASKS = 51;
        private const uint RETRO_ENVIRONMENT_GET_CORE_OPTIONS_VERSION = 52;
        private const uint RETRO_ENVIRONMENT_GET_PREFERRED_HW_RENDER = 56;
        private const uint RETRO_ENVIRONMENT_GET_MESSAGE_INTERFACE_VERSION = 59;

        private const int RETRO_PIXEL_FORMAT_0RGB1555 = 0;
        private const int RETRO_PIXEL_FORMAT_XRGB8888 = 1;
        private const int RETRO_PIXEL_FORMAT_RGB565 = 2;
        private const uint RETRO_MEMORY_SAVE_RAM = 0;

        private const uint RETRO_DEVICE_JOYPAD = 1;
        private const uint RETRO_DEVICE_KEYBOARD = 3;
        private const uint RETRO_DEVICE_ANALOG = 5;
        private const uint RETRO_DEVICE_POINTER = 6;

        public const uint JOYPAD_B = 0;
        public const uint JOYPAD_Y = 1;
        public const uint JOYPAD_SELECT = 2;
        public const uint JOYPAD_START = 3;
        public const uint JOYPAD_UP = 4;
        public const uint JOYPAD_DOWN = 5;
        public const uint JOYPAD_LEFT = 6;
        public const uint JOYPAD_RIGHT = 7;
        public const uint JOYPAD_A = 8;
        public const uint JOYPAD_X = 9;
        public const uint JOYPAD_L = 10;
        public const uint JOYPAD_R = 11;
        public const uint JOYPAD_L2 = 12;
        public const uint JOYPAD_R2 = 13;
        public const uint JOYPAD_L3 = 14;
        public const uint JOYPAD_R3 = 15;

        private const uint RETRO_DEVICE_INDEX_ANALOG_LEFT = 0;
        private const uint RETRO_DEVICE_INDEX_ANALOG_RIGHT = 1;
        private const uint RETRO_DEVICE_ID_ANALOG_X = 0;
        private const uint RETRO_DEVICE_ID_ANALOG_Y = 1;

        private const uint RETRO_DEVICE_ID_POINTER_X = 0;
        private const uint RETRO_DEVICE_ID_POINTER_Y = 1;
        private const uint RETRO_DEVICE_ID_POINTER_PRESSED = 2;

        private const uint RETROK_0 = 48;
        private const uint RETROK_1 = 49;
        private const uint RETROK_2 = 50;
        private const uint RETROK_3 = 51;
        private const uint RETROK_4 = 52;
        private const uint RETROK_5 = 53;
        private const uint RETROK_6 = 54;
        private const uint RETROK_7 = 55;
        private const uint RETROK_8 = 56;
        private const uint RETROK_9 = 57;
        private const uint RETROK_ASTERISK = 42;
        private const uint RETROK_HASH = 35;
        private const uint RETROK_KP0 = 256;
        private const uint RETROK_KP1 = 257;
        private const uint RETROK_KP2 = 258;
        private const uint RETROK_KP3 = 259;
        private const uint RETROK_KP4 = 260;
        private const uint RETROK_KP5 = 261;
        private const uint RETROK_KP6 = 262;
        private const uint RETROK_KP7 = 263;
        private const uint RETROK_KP8 = 264;
        private const uint RETROK_KP9 = 265;
        private const uint RETROK_KP_DIVIDE = 267;
        private const uint RETROK_KP_MULTIPLY = 268;

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [StructLayout(LayoutKind.Sequential)]
        private struct RetroSystemInfo
        {
            public IntPtr LibraryName;
            public IntPtr LibraryVersion;
            public IntPtr ValidExtensions;
            [MarshalAs(UnmanagedType.I1)] public bool NeedFullpath;
            [MarshalAs(UnmanagedType.I1)] public bool BlockExtract;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RetroGameInfo { public IntPtr Path; public IntPtr Data; public UIntPtr Size; public IntPtr Meta; }

        [StructLayout(LayoutKind.Sequential)]
        private struct RetroVariable { public IntPtr Key; public IntPtr Value; }

        [StructLayout(LayoutKind.Sequential)]
        private struct RetroKeyboardCallback { public IntPtr Callback; }

        [StructLayout(LayoutKind.Sequential)]
        private struct RetroGameGeometry { public uint BaseWidth; public uint BaseHeight; public uint MaxWidth; public uint MaxHeight; public float AspectRatio; }

        [StructLayout(LayoutKind.Sequential)]
        private struct RetroSystemTiming { public double Fps; public double SampleRate; }

        [StructLayout(LayoutKind.Sequential)]
        private struct RetroSystemAvInfo { public RetroGameGeometry Geometry; public RetroSystemTiming Timing; }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)][return: MarshalAs(UnmanagedType.I1)] private delegate bool RetroEnvironmentDelegate(uint cmd, IntPtr data);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void RetroVideoRefreshDelegate(IntPtr data, uint width, uint height, UIntPtr pitch);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void RetroAudioSampleDelegate(short left, short right);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate UIntPtr RetroAudioSampleBatchDelegate(IntPtr data, UIntPtr frames);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void RetroInputPollDelegate();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate short RetroInputStateDelegate(uint port, uint device, uint index, uint id);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void RetroKeyboardEventDelegate([MarshalAs(UnmanagedType.I1)] bool down, uint keycode, uint character, ushort keyModifiers);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void RetroVoidDelegate();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void RetroGetSystemInfoDelegate(out RetroSystemInfo info);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void RetroSetEnvironmentDelegate(RetroEnvironmentDelegate cb);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void RetroSetVideoRefreshDelegate(RetroVideoRefreshDelegate cb);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void RetroSetAudioSampleDelegate(RetroAudioSampleDelegate cb);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void RetroSetAudioSampleBatchDelegate(RetroAudioSampleBatchDelegate cb);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void RetroSetInputPollDelegate(RetroInputPollDelegate cb);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void RetroSetInputStateDelegate(RetroInputStateDelegate cb);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)][return: MarshalAs(UnmanagedType.I1)] private delegate bool RetroLoadGameDelegate(ref RetroGameInfo game);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void RetroGetSystemAvInfoDelegate(out RetroSystemAvInfo info);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate UIntPtr RetroSerializeSizeDelegate();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)][return: MarshalAs(UnmanagedType.I1)] private delegate bool RetroSerializeDelegate(IntPtr data, UIntPtr size);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)][return: MarshalAs(UnmanagedType.I1)] private delegate bool RetroUnserializeDelegate(IntPtr data, UIntPtr size);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void RetroCheatSetDelegate(uint index, [MarshalAs(UnmanagedType.I1)] bool enabled, IntPtr code);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr RetroGetMemoryDataDelegate(uint id);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate UIntPtr RetroGetMemorySizeDelegate(uint id);

        public bool IsRunning => _running;
        public bool IsPaused { get => _paused; set { _paused = value; _audio?.SetPaused(value); if (value) ClearVirtualInputs(); } }
        public double SpeedMultiplier { get; set; } = 1.0;
        public KeyBindingsConfig Bindings { get; set; } = KeyBindingsConfig.CreateDefaultDpad();
        public bool IsMuted { get => _isMuted; set { _isMuted = value; if (_audio != null) _audio.IsMuted = value; } }
        public float Volume { get => _volume; set { _volume = Math.Clamp(value, 0f, 1f); if (_audio != null) _audio.Volume = _volume; } }
        public bool IsGamepadConnected => _gamepad.IsConnected;

        public event Action<WriteableBitmap>? FrameReady;
        public event Action<string>? RuntimeError;

        private readonly GamepadInput _gamepad = new();
        private volatile bool _pointerPressed;
        private volatile int _pointerX;
        private volatile int _pointerY;
        private int _virtualJoypadMask;
        private int _virtualJ2meMask;

        public void SetPointerState(bool pressed, short x, short y) { _pointerPressed = pressed; _pointerX = x; _pointerY = y; }

        public void SetVirtualJoypad(uint joypadId, bool pressed)
        {
            if (joypadId > 15) return;
            int bit = 1 << (int)joypadId;
            if (pressed) Interlocked.Or(ref _virtualJoypadMask, bit);
            else Interlocked.And(ref _virtualJoypadMask, ~bit);
        }

        public void SetVirtualJ2meKey(int index, bool pressed)
        {
            if (index < 0 || index > 11) return;
            int bit = 1 << index;
            if (pressed) Interlocked.Or(ref _virtualJ2meMask, bit);
            else Interlocked.And(ref _virtualJ2meMask, ~bit);
        }

        public void ClearVirtualInputs()
        {
            Interlocked.Exchange(ref _virtualJoypadMask, 0);
            Interlocked.Exchange(ref _virtualJ2meMask, 0);
            _pointerPressed = false;
        }

        private readonly object _coreLock = new();
        private readonly Dictionary<string, IntPtr> _coreOptionPtrs = new(StringComparer.OrdinalIgnoreCase);
        private readonly bool[] _prevJ2meStates = new bool[12];
        private IntPtr _coreHandle = IntPtr.Zero;
        private Thread? _emuThread;
        private volatile bool _running;
        private volatile bool _gameLoaded;
        private volatile bool _paused;
        private volatile bool _isMuted;
        private float _volume = 0.85f;
        private bool _skipAudioThisFrame;
        private string? _activeSramPath;
        private int _pixelFormat = RETRO_PIXEL_FORMAT_0RGB1555;
        private double _targetFps = 60.0;

        private readonly Dispatcher _dispatcher;
        private WriteableBitmap? _bitmap;
        private byte[] _frameBuffer = Array.Empty<byte>();
        private int _frameWidth, _frameHeight;
        private readonly object _frameLock = new();
        private volatile bool _renderPending;
        private IntPtr _systemDirPtr = IntPtr.Zero;
        private IntPtr _saveDirPtr = IntPtr.Zero;
        private IntPtr _corePathPtr = IntPtr.Zero;
        private WaveOutAudioPlayer? _audio;

        private RetroEnvironmentDelegate? _envCb;
        private RetroVideoRefreshDelegate? _videoCb;
        private RetroAudioSampleDelegate? _audioSampleCb;
        private RetroAudioSampleBatchDelegate? _audioBatchCb;
        private RetroInputPollDelegate? _inputPollCb;
        private RetroInputStateDelegate? _inputStateCb;
        private RetroKeyboardEventDelegate? _keyboardEventCb;

        private RetroVoidDelegate? _retroInit, _retroDeinit, _retroRun, _retroUnloadGame, _retroCheatReset;
        private RetroLoadGameDelegate? _retroLoadGame;
        private RetroGetSystemInfoDelegate? _retroGetSystemInfo;
        private RetroGetSystemAvInfoDelegate? _retroGetAvInfo;
        private RetroSerializeSizeDelegate? _retroSerializeSize;
        private RetroSerializeDelegate? _retroSerialize;
        private RetroUnserializeDelegate? _retroUnserialize;
        private RetroCheatSetDelegate? _retroCheatSet;
        private RetroGetMemoryDataDelegate? _retroGetMemoryData;
        private RetroGetMemorySizeDelegate? _retroGetMemorySize;

        public LibretroEngine(Dispatcher dispatcher) => _dispatcher = dispatcher;

        public bool SaveScreenshot(string filePath, out string error)
        {
            error = string.Empty;
            byte[] copy;
            int w, h;

            lock (_frameLock)
            {
                if (_frameWidth <= 0 || _frameHeight <= 0 || _frameBuffer.Length < _frameWidth * _frameHeight * 4)
                { error = "No active video frame to capture."; return false; }

                w = _frameWidth;
                h = _frameHeight;
                copy = new byte[w * h * 4];
                Buffer.BlockCopy(_frameBuffer, 0, copy, 0, copy.Length);
            }

            try
            {
                string? dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

                var src = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, copy, w * 4);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(src));
                using var fs = File.Create(filePath);
                encoder.Save(fs);
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        private void InitCoreOptions(Dictionary<string, string>? extraOptions)
        {
            FreeCoreOptions();
            SetCoreOption("pcsx2_renderer", "Software");
            SetCoreOption("pcsx2_fastboot", "enabled");
            SetCoreOption("pcsx2_enable_hw_hacks", "disabled");

            if (extraOptions != null)
            {
                foreach (var kv in extraOptions)
                    SetCoreOption(kv.Key, kv.Value);
            }
        }

        private void SetCoreOption(string key, string value)
        {
            if (_coreOptionPtrs.TryGetValue(key, out IntPtr existing) && existing != IntPtr.Zero)
                Marshal.FreeCoTaskMem(existing);
            _coreOptionPtrs[key] = Marshal.StringToCoTaskMemUTF8(value);
        }

        private void FreeCoreOptions()
        {
            foreach (var ptr in _coreOptionPtrs.Values)
                if (ptr != IntPtr.Zero) Marshal.FreeCoTaskMem(ptr);
            _coreOptionPtrs.Clear();
        }

        public bool Start(string coreDllPath, string romPath, string? sramPath, out string error, Dictionary<string, string>? coreOptions = null)
        {
            Stop();
            error = string.Empty;

            if (!File.Exists(coreDllPath)) { error = $"Core not found:\n{coreDllPath}"; return false; }
            if (!File.Exists(romPath)) { error = $"ROM not found:\n{romPath}"; return false; }

            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string systemDir = Path.Combine(baseDir, "System");
                string savesDir = Path.Combine(baseDir, "Saves");
                Directory.CreateDirectory(systemDir);
                Directory.CreateDirectory(savesDir);

                _activeSramPath = sramPath;
                _systemDirPtr = Marshal.StringToCoTaskMemUTF8(systemDir);
                _saveDirPtr = Marshal.StringToCoTaskMemUTF8(savesDir);
                _corePathPtr = Marshal.StringToCoTaskMemUTF8(coreDllPath);
                Array.Clear(_prevJ2meStates, 0, _prevJ2meStates.Length);
                ClearVirtualInputs();
                _keyboardEventCb = null;
                InitCoreOptions(coreOptions);

                _coreHandle = NativeLibrary.Load(coreDllPath);
                _pixelFormat = RETRO_PIXEL_FORMAT_0RGB1555;

                _retroInit = GetFunc<RetroVoidDelegate>("retro_init");
                _retroDeinit = GetFunc<RetroVoidDelegate>("retro_deinit");
                _retroRun = GetFunc<RetroVoidDelegate>("retro_run");
                _retroUnloadGame = GetFunc<RetroVoidDelegate>("retro_unload_game");
                _retroLoadGame = GetFunc<RetroLoadGameDelegate>("retro_load_game");
                _retroGetAvInfo = GetFunc<RetroGetSystemAvInfoDelegate>("retro_get_system_av_info");
                _retroGetSystemInfo = GetOptionalFunc<RetroGetSystemInfoDelegate>("retro_get_system_info");
                _retroSerializeSize = GetOptionalFunc<RetroSerializeSizeDelegate>("retro_serialize_size");
                _retroSerialize = GetOptionalFunc<RetroSerializeDelegate>("retro_serialize");
                _retroUnserialize = GetOptionalFunc<RetroUnserializeDelegate>("retro_unserialize");
                _retroCheatReset = GetOptionalFunc<RetroVoidDelegate>("retro_cheat_reset");
                _retroCheatSet = GetOptionalFunc<RetroCheatSetDelegate>("retro_cheat_set");
                _retroGetMemoryData = GetOptionalFunc<RetroGetMemoryDataDelegate>("retro_get_memory_data");
                _retroGetMemorySize = GetOptionalFunc<RetroGetMemorySizeDelegate>("retro_get_memory_size");

                _envCb = EnvironmentCallback;
                _videoCb = VideoRefreshCallback;
                _audioSampleCb = AudioSampleCallback;
                _audioBatchCb = AudioSampleBatchCallback;
                _inputPollCb = InputPollCallback;
                _inputStateCb = InputStateCallback;

                GetFunc<RetroSetEnvironmentDelegate>("retro_set_environment")(_envCb);
                GetFunc<RetroSetVideoRefreshDelegate>("retro_set_video_refresh")(_videoCb);
                GetFunc<RetroSetAudioSampleDelegate>("retro_set_audio_sample")(_audioSampleCb);
                GetFunc<RetroSetAudioSampleBatchDelegate>("retro_set_audio_sample_batch")(_audioBatchCb);
                GetFunc<RetroSetInputPollDelegate>("retro_set_input_poll")(_inputPollCb);
                GetFunc<RetroSetInputStateDelegate>("retro_set_input_state")(_inputStateCb);

                bool needFullpath = false;
                if (_retroGetSystemInfo != null) { _retroGetSystemInfo(out var sysInfo); needFullpath = sysInfo.NeedFullpath; }
                string ext = Path.GetExtension(romPath).ToLowerInvariant();
                if (new FileInfo(romPath).Length > 64L * 1024 * 1024 || ext is ".iso" or ".chd" or ".cso" or ".cue" or ".pbp" or ".jar")
                    needFullpath = true;

                _retroInit();

                IntPtr romPathPtr = Marshal.StringToCoTaskMemUTF8(romPath);
                IntPtr romDataPtr = IntPtr.Zero;
                bool loaded;

                try
                {
                    var gameInfo = new RetroGameInfo { Path = romPathPtr, Data = IntPtr.Zero, Size = UIntPtr.Zero, Meta = IntPtr.Zero };
                    if (!needFullpath)
                    {
                        byte[] romBytes = File.ReadAllBytes(romPath);
                        romDataPtr = Marshal.AllocHGlobal(romBytes.Length);
                        Marshal.Copy(romBytes, 0, romDataPtr, romBytes.Length);
                        gameInfo.Data = romDataPtr;
                        gameInfo.Size = (UIntPtr)romBytes.Length;
                    }
                    loaded = _retroLoadGame(ref gameInfo);
                }
                finally
                {
                    if (romDataPtr != IntPtr.Zero) Marshal.FreeHGlobal(romDataPtr);
                    Marshal.FreeCoTaskMem(romPathPtr);
                }

                if (!loaded)
                {
                    Stop();
                    error = "Core failed to load this ROM (verify file format or required BIOS).";
                    return false;
                }

                _gameLoaded = true;
                LoadSramFromDisk();
                _retroGetAvInfo(out var avInfo);
                _targetFps = avInfo.Timing.Fps > 10 && avInfo.Timing.Fps < 240 ? avInfo.Timing.Fps : 60.0;
                uint sampleRate = avInfo.Timing.SampleRate >= 8000 && avInfo.Timing.SampleRate <= 192000
                    ? (uint)Math.Round(avInfo.Timing.SampleRate) : 44100u;

                _audio = new WaveOutAudioPlayer(sampleRate) { IsMuted = _isMuted, Volume = _volume };
                _paused = false;
                _renderPending = false;
                _running = true;
                _emuThread = new Thread(EmulationLoop) { IsBackground = true, Priority = ThreadPriority.Normal, Name = "GreyEmu-CoreLoop" };
                _emuThread.Start();
                return true;
            }
            catch (Exception ex) { Stop(); error = ex.Message; return false; }
        }

        private void LoadSramFromDisk()
        {
            if (string.IsNullOrWhiteSpace(_activeSramPath) || !File.Exists(_activeSramPath) || _retroGetMemoryData == null || _retroGetMemorySize == null) return;
            try
            {
                IntPtr memPtr = _retroGetMemoryData(RETRO_MEMORY_SAVE_RAM);
                nuint memSize = (nuint)_retroGetMemorySize(RETRO_MEMORY_SAVE_RAM);
                if (memPtr == IntPtr.Zero || memSize == 0 || memSize > 16 * 1024 * 1024) return;
                byte[] bytes = File.ReadAllBytes(_activeSramPath);
                int toCopy = Math.Min(bytes.Length, (int)memSize);
                if (toCopy > 0) Marshal.Copy(bytes, 0, memPtr, toCopy);
            }
            catch { }
        }

        private void SaveSramToDisk()
        {
            if (string.IsNullOrWhiteSpace(_activeSramPath) || _retroGetMemoryData == null || _retroGetMemorySize == null) return;
            try
            {
                IntPtr memPtr = _retroGetMemoryData(RETRO_MEMORY_SAVE_RAM);
                nuint memSize = (nuint)_retroGetMemorySize(RETRO_MEMORY_SAVE_RAM);
                if (memPtr == IntPtr.Zero || memSize == 0 || memSize > 16 * 1024 * 1024) return;
                byte[] bytes = new byte[(int)memSize];
                Marshal.Copy(memPtr, bytes, 0, bytes.Length);
                string? dir = Path.GetDirectoryName(_activeSramPath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllBytes(_activeSramPath, bytes);
            }
            catch { }
        }

        public bool SaveState(string filePath, out string error)
        {
            error = string.Empty;
            if (!_running || _coreHandle == IntPtr.Zero || _retroSerializeSize == null || _retroSerialize == null)
            { error = "Save states are not supported by this core."; return false; }

            if (!Monitor.TryEnter(_coreLock, 500))
            { error = "Core is busy, try again."; return false; }

            try
            {
                if (!_running || _coreHandle == IntPtr.Zero) { error = "Game is not running."; return false; }
                nuint size = (nuint)_retroSerializeSize();
                if (size == 0) { error = "Core returned empty state size."; return false; }
                byte[] buffer = new byte[(int)size];
                fixed (byte* ptr = buffer)
                    if (!_retroSerialize((IntPtr)ptr, (UIntPtr)size)) { error = "Core failed to serialize state."; return false; }
                string? dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                File.WriteAllBytes(filePath, buffer);
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
            finally { Monitor.Exit(_coreLock); }
        }

        public bool LoadState(string filePath, out string error)
        {
            error = string.Empty;
            if (!_running || _coreHandle == IntPtr.Zero || _retroUnserialize == null) { error = "Load states not supported by this core."; return false; }
            if (!File.Exists(filePath)) { error = "Save state file not found."; return false; }

            if (!Monitor.TryEnter(_coreLock, 1000))
            { error = "Core is busy, try again."; return false; }

            try
            {
                if (!_running || _coreHandle == IntPtr.Zero) { error = "Game is not running."; return false; }
                byte[] buffer = File.ReadAllBytes(filePath);
                if (buffer.Length == 0) { error = "Save state file is empty."; return false; }
                fixed (byte* ptr = buffer)
                    if (!_retroUnserialize((IntPtr)ptr, (UIntPtr)buffer.Length)) { error = "Core failed to load this save state."; return false; }
                return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
            finally { Monitor.Exit(_coreLock); }
        }

        public void ApplyCheats(IEnumerable<(bool Enabled, string Code)> cheats)
        {
            if (!_running || _coreHandle == IntPtr.Zero || _retroCheatReset == null || _retroCheatSet == null) return;
            if (!Monitor.TryEnter(_coreLock, 500)) return;
            try
            {
                if (!_running || _coreHandle == IntPtr.Zero) return;
                _retroCheatReset();
                uint idx = 0;
                foreach (var (enabled, code) in cheats)
                {
                    if (string.IsNullOrWhiteSpace(code)) continue;
                    IntPtr codePtr = Marshal.StringToCoTaskMemUTF8(code.Trim());
                    try { _retroCheatSet(idx++, enabled, codePtr); }
                    finally { Marshal.FreeCoTaskMem(codePtr); }
                }
            }
            catch { }
            finally { Monitor.Exit(_coreLock); }
        }

        public void Stop()
        {
            _running = false;
            _paused = false;
            ClearVirtualInputs();
            _keyboardEventCb = null;

            if (_emuThread != null && _emuThread.IsAlive && Thread.CurrentThread != _emuThread)
            {
                _emuThread.Join(2000);
                _emuThread = null;
            }

            _audio?.Dispose();
            _audio = null;

            lock (_coreLock)
            {
                if (_coreHandle != IntPtr.Zero)
                {
                    if (_gameLoaded)
                    {
                        SaveSramToDisk();
                        try { _retroUnloadGame?.Invoke(); } catch { }
                        _gameLoaded = false;
                    }
                    try { _retroDeinit?.Invoke(); } catch { }
                    try { NativeLibrary.Free(_coreHandle); } catch { }
                    _coreHandle = IntPtr.Zero;
                }

                _activeSramPath = null;
                FreeCoreOptions();
                if (_systemDirPtr != IntPtr.Zero) { Marshal.FreeCoTaskMem(_systemDirPtr); _systemDirPtr = IntPtr.Zero; }
                if (_saveDirPtr != IntPtr.Zero) { Marshal.FreeCoTaskMem(_saveDirPtr); _saveDirPtr = IntPtr.Zero; }
                if (_corePathPtr != IntPtr.Zero) { Marshal.FreeCoTaskMem(_corePathPtr); _corePathPtr = IntPtr.Zero; }
            }

            _bitmap = null;
            _frameWidth = _frameHeight = 0;
            _renderPending = false;
        }

        private T GetFunc<T>(string name) where T : Delegate => Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(_coreHandle, name));
        private T? GetOptionalFunc<T>(string name) where T : Delegate => NativeLibrary.TryGetExport(_coreHandle, name, out IntPtr ptr) ? Marshal.GetDelegateForFunctionPointer<T>(ptr) : null;

        private void DispatchJ2meKeyboardEvents()
        {
            var kbCb = _keyboardEventCb;
            if (kbCb == null || _paused) return;

            for (int i = 0; i < 12; i++)
            {
                bool now = IsJ2meKeyDown(i);
                if (now != _prevJ2meStates[i])
                {
                    _prevJ2meStates[i] = now;
                    uint retroKey = i switch
                    {
                        0 => RETROK_0, 1 => RETROK_1, 2 => RETROK_2, 3 => RETROK_3, 4 => RETROK_4,
                        5 => RETROK_5, 6 => RETROK_6, 7 => RETROK_7, 8 => RETROK_8, 9 => RETROK_9,
                        10 => RETROK_ASTERISK,
                        11 => RETROK_HASH,
                        _ => 0
                    };
                    uint ch = i switch { >= 0 and <= 9 => (uint)('0' + i), 10 => '*', 11 => '#', _ => 0 };
                    try { kbCb(now, retroKey, ch, 0); } catch { }
                }
            }
        }

        private void EmulationLoop()
        {
            var sw = Stopwatch.StartNew();
            double nextFrameTime = sw.Elapsed.TotalMilliseconds;
            double speedAccumulator = 0.0;

            try
            {
                while (_running)
                {
                    double frameDurationMs = 1000.0 / (_targetFps > 10 ? _targetFps : 60.0);
                    if (_paused) { Thread.Sleep(16); nextFrameTime = sw.Elapsed.TotalMilliseconds + frameDurationMs; continue; }

                    double speed = Math.Clamp(SpeedMultiplier, 1.0, 7.0);
                    speedAccumulator += speed;
                    int framesToRun = Math.Max(1, (int)Math.Floor(speedAccumulator));
                    speedAccumulator -= framesToRun;

                    for (int i = 0; i < framesToRun && _running && !_paused; i++)
                    {
                        _skipAudioThisFrame = (speed > 1.01) && (i < framesToRun - 1);
                        lock (_coreLock)
                        {
                            if (_running && !_paused)
                            {
                                DispatchJ2meKeyboardEvents();
                                _retroRun?.Invoke();
                            }
                        }
                    }

                    nextFrameTime += frameDurationMs;
                    double remaining = nextFrameTime - sw.Elapsed.TotalMilliseconds;
                    if (remaining > 2.0) Thread.Sleep((int)(remaining - 1.0));
                    while (_running && !_paused && sw.Elapsed.TotalMilliseconds < nextFrameTime) Thread.SpinWait(20);
                    if (sw.Elapsed.TotalMilliseconds - nextFrameTime > frameDurationMs * 4) nextFrameTime = sw.Elapsed.TotalMilliseconds;
                }
            }
            catch (Exception ex)
            {
                _running = false;
                _dispatcher.BeginInvoke(new Action(() => RuntimeError?.Invoke($"Core runtime error:\n{ex.Message}")));
            }
        }

        private bool EnvironmentCallback(uint cmd, IntPtr data)
        {
            switch (cmd)
            {
                case RETRO_ENVIRONMENT_SET_PIXEL_FORMAT:
                    if (data != IntPtr.Zero) { _pixelFormat = Marshal.ReadInt32(data); return true; }
                    return false;
                case RETRO_ENVIRONMENT_SET_KEYBOARD_CALLBACK:
                    if (data != IntPtr.Zero)
                    {
                        var kb = Marshal.PtrToStructure<RetroKeyboardCallback>(data);
                        _keyboardEventCb = kb.Callback != IntPtr.Zero
                            ? Marshal.GetDelegateForFunctionPointer<RetroKeyboardEventDelegate>(kb.Callback)
                            : null;
                        return true;
                    }
                    return false;
                case RETRO_ENVIRONMENT_GET_SYSTEM_DIRECTORY:
                case RETRO_ENVIRONMENT_GET_CORE_ASSETS_DIRECTORY:
                    if (data != IntPtr.Zero) { Marshal.WriteIntPtr(data, _systemDirPtr); return true; }
                    return false;
                case RETRO_ENVIRONMENT_GET_SAVE_DIRECTORY:
                    if (data != IntPtr.Zero) { Marshal.WriteIntPtr(data, _saveDirPtr); return true; }
                    return false;
                case RETRO_ENVIRONMENT_GET_LIBRETRO_PATH:
                    if (data != IntPtr.Zero && _corePathPtr != IntPtr.Zero) { Marshal.WriteIntPtr(data, _corePathPtr); return true; }
                    return false;
                case RETRO_ENVIRONMENT_GET_VARIABLE:
                    if (data != IntPtr.Zero)
                    {
                        var v = Marshal.PtrToStructure<RetroVariable>(data);
                        string? key = v.Key != IntPtr.Zero ? Marshal.PtrToStringUTF8(v.Key) : null;
                        if (!string.IsNullOrEmpty(key) && _coreOptionPtrs.TryGetValue(key, out IntPtr valPtr))
                        {
                            v.Value = valPtr;
                            Marshal.StructureToPtr(v, data, false);
                            return true;
                        }
                        v.Value = IntPtr.Zero;
                        Marshal.StructureToPtr(v, data, false);
                    }
                    return false;
                case RETRO_ENVIRONMENT_GET_OVERSCAN:
                    if (data != IntPtr.Zero) { Marshal.WriteByte(data, 0); return true; }
                    return false;
                case RETRO_ENVIRONMENT_GET_CAN_DUPE:
                    if (data != IntPtr.Zero) { Marshal.WriteByte(data, 1); return true; }
                    return false;
                case RETRO_ENVIRONMENT_GET_VARIABLE_UPDATE:
                    if (data != IntPtr.Zero) { Marshal.WriteByte(data, 0); return true; }
                    return false;
                case RETRO_ENVIRONMENT_GET_FASTFORWARDING:
                    if (data != IntPtr.Zero) { Marshal.WriteByte(data, SpeedMultiplier > 1.01 ? (byte)1 : (byte)0); return true; }
                    return false;
                case RETRO_ENVIRONMENT_GET_CORE_OPTIONS_VERSION:
                case RETRO_ENVIRONMENT_GET_MESSAGE_INTERFACE_VERSION:
                case RETRO_ENVIRONMENT_GET_LANGUAGE:
                    if (data != IntPtr.Zero) { Marshal.WriteInt32(data, 0); return true; }
                    return false;
                case RETRO_ENVIRONMENT_GET_AUDIO_VIDEO_ENABLE:
                    if (data != IntPtr.Zero) { Marshal.WriteInt32(data, 3); return true; }
                    return false;
                case RETRO_ENVIRONMENT_SET_SYSTEM_AV_INFO:
                    if (data != IntPtr.Zero)
                    {
                        var avInfo = Marshal.PtrToStructure<RetroSystemAvInfo>(data);
                        if (avInfo.Timing.Fps > 10 && avInfo.Timing.Fps < 240) _targetFps = avInfo.Timing.Fps;
                        return true;
                    }
                    return false;
                case RETRO_ENVIRONMENT_SET_PERFORMANCE_LEVEL:
                case RETRO_ENVIRONMENT_SET_INPUT_DESCRIPTORS:
                case RETRO_ENVIRONMENT_SET_VARIABLES:
                case RETRO_ENVIRONMENT_SET_CONTROLLER_INFO:
                case RETRO_ENVIRONMENT_SET_GEOMETRY:
                case RETRO_ENVIRONMENT_SET_MESSAGE:
                case RETRO_ENVIRONMENT_SET_SUPPORT_ACHIEVEMENTS:
                case RETRO_ENVIRONMENT_SET_SERIALIZATION_QUIRKS:
                    return true;
                case RETRO_ENVIRONMENT_SET_ROTATION:
                case RETRO_ENVIRONMENT_SET_HW_RENDER:
                case RETRO_ENVIRONMENT_GET_PREFERRED_HW_RENDER:
                case RETRO_ENVIRONMENT_GET_INPUT_BITMASKS:
                case RETRO_ENVIRONMENT_GET_LOG_INTERFACE:
                default:
                    return false;
            }
        }

        private void VideoRefreshCallback(IntPtr data, uint width, uint height, UIntPtr pitch)
        {
            if (data == IntPtr.Zero || data == new IntPtr(-1) || width == 0 || height == 0 || width > 4096 || height > 4096 || !_running) return;
            int w = (int)width, h = (int)height, srcPitch = (int)pitch, requiredBytes = w * h * 4;
            if (srcPitch <= 0) return;

            lock (_frameLock)
            {
                if (_frameBuffer.Length != requiredBytes) _frameBuffer = new byte[requiredBytes];
                _frameWidth = w;
                _frameHeight = h;

                fixed (byte* dstBase = _frameBuffer)
                {
                    byte* srcBase = (byte*)data;
                    if (_pixelFormat == RETRO_PIXEL_FORMAT_XRGB8888)
                    {
                        int rowBytes = w * 4;
                        for (int y = 0; y < h; y++) Buffer.MemoryCopy(srcBase + y * srcPitch, dstBase + y * rowBytes, rowBytes, rowBytes);
                    }
                    else if (_pixelFormat == RETRO_PIXEL_FORMAT_RGB565)
                    {
                        for (int y = 0; y < h; y++)
                        {
                            ushort* srcRow = (ushort*)(srcBase + y * srcPitch);
                            uint* dstRow = (uint*)(dstBase + y * w * 4);
                            for (int x = 0; x < w; x++)
                            {
                                ushort p = srcRow[x];
                                dstRow[x] = 0xFF000000u | ((uint)(((p >> 11) & 0x1F) * 255 / 31) << 16) | ((uint)(((p >> 5) & 0x3F) * 255 / 63) << 8) | (uint)((p & 0x1F) * 255 / 31);
                            }
                        }
                    }
                    else
                    {
                        for (int y = 0; y < h; y++)
                        {
                            ushort* srcRow = (ushort*)(srcBase + y * srcPitch);
                            uint* dstRow = (uint*)(dstBase + y * w * 4);
                            for (int x = 0; x < w; x++)
                            {
                                ushort p = srcRow[x];
                                dstRow[x] = 0xFF000000u | ((uint)(((p >> 10) & 0x1F) * 255 / 31) << 16) | ((uint)(((p >> 5) & 0x1F) * 255 / 31) << 8) | (uint)((p & 0x1F) * 255 / 31);
                            }
                        }
                    }
                }
            }

            if (_renderPending) return;
            _renderPending = true;
            _dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                try
                {
                    if (!_running) return;
                    lock (_frameLock)
                    {
                        if (_frameWidth <= 0 || _frameHeight <= 0 || _frameBuffer.Length < _frameWidth * _frameHeight * 4) return;
                        if (_bitmap == null || _bitmap.PixelWidth != _frameWidth || _bitmap.PixelHeight != _frameHeight)
                        {
                            _bitmap = new WriteableBitmap(_frameWidth, _frameHeight, 96, 96, PixelFormats.Bgr32, null);
                            FrameReady?.Invoke(_bitmap);
                        }
                        _bitmap.WritePixels(new Int32Rect(0, 0, _frameWidth, _frameHeight), _frameBuffer, _frameWidth * 4, 0);
                    }
                }
                catch { }
                finally { _renderPending = false; }
            }));
        }

        private void AudioSampleCallback(short left, short right) { if (_running && !_paused && !_skipAudioThisFrame) _audio?.PushSingleSample(left, right); }

        private UIntPtr AudioSampleBatchCallback(IntPtr data, UIntPtr frames)
        {
            if (data == IntPtr.Zero || frames == UIntPtr.Zero) return UIntPtr.Zero;
            if (_running && !_paused && !_skipAudioThisFrame) _audio?.PushSamples((short*)data, (int)frames);
            return frames;
        }

        private void InputPollCallback() => _gamepad.Poll();

        private static bool IsVkDown(int vk) => vk > 0 && (GetAsyncKeyState(vk) & 0x8000) != 0;

        private bool IsJoypadPressed(int vk, uint joypadId) =>
            IsVkDown(vk) ||
            ((Volatile.Read(ref _virtualJoypadMask) & (1 << (int)joypadId)) != 0) ||
            _gamepad.IsJoypadPressed(joypadId);

        private short Key(int vk, uint joypadId) => IsJoypadPressed(vk, joypadId) ? (short)1 : (short)0;

        private bool IsJ2meKeyDown(int index)
        {
            if ((Volatile.Read(ref _virtualJ2meMask) & (1 << index)) != 0)
                return true;

            var b = Bindings;
            return index switch
            {
                0 => IsVkDown(b.Num0) || IsVkDown(0x60),
                1 => IsVkDown(b.Num1) || IsVkDown(0x61),
                2 => IsVkDown(b.Num2) || IsVkDown(0x62),
                3 => IsVkDown(b.Num3) || IsVkDown(0x63),
                4 => IsVkDown(b.Num4) || IsVkDown(0x64),
                5 => IsVkDown(b.Num5) || IsVkDown(0x65),
                6 => IsVkDown(b.Num6) || IsVkDown(0x66),
                7 => IsVkDown(b.Num7) || IsVkDown(0x67),
                8 => IsVkDown(b.Num8) || IsVkDown(0x68),
                9 => IsVkDown(b.Num9) || IsVkDown(0x69),
                10 => IsVkDown(b.NumStar) || IsVkDown(0x6A),
                11 => IsVkDown(b.NumHash) || IsVkDown(0x6F),
                _ => false
            };
        }

        private short InputStateCallback(uint port, uint device, uint index, uint id)
        {
            if (port != 0 || _paused) return 0;

            if (device == RETRO_DEVICE_POINTER)
            {
                if (index != 0) return 0;
                return id switch
                {
                    RETRO_DEVICE_ID_POINTER_X => (short)_pointerX,
                    RETRO_DEVICE_ID_POINTER_Y => (short)_pointerY,
                    RETRO_DEVICE_ID_POINTER_PRESSED => _pointerPressed ? (short)1 : (short)0,
                    _ => (short)0
                };
            }

            if (device == RETRO_DEVICE_KEYBOARD)
            {
                return id switch
                {
                    RETROK_0 or RETROK_KP0 => IsJ2meKeyDown(0) ? (short)1 : (short)0,
                    RETROK_1 or RETROK_KP1 => IsJ2meKeyDown(1) ? (short)1 : (short)0,
                    RETROK_2 or RETROK_KP2 => IsJ2meKeyDown(2) ? (short)1 : (short)0,
                    RETROK_3 or RETROK_KP3 => IsJ2meKeyDown(3) ? (short)1 : (short)0,
                    RETROK_4 or RETROK_KP4 => IsJ2meKeyDown(4) ? (short)1 : (short)0,
                    RETROK_5 or RETROK_KP5 => IsJ2meKeyDown(5) ? (short)1 : (short)0,
                    RETROK_6 or RETROK_KP6 => IsJ2meKeyDown(6) ? (short)1 : (short)0,
                    RETROK_7 or RETROK_KP7 => IsJ2meKeyDown(7) ? (short)1 : (short)0,
                    RETROK_8 or RETROK_KP8 => IsJ2meKeyDown(8) ? (short)1 : (short)0,
                    RETROK_9 or RETROK_KP9 => IsJ2meKeyDown(9) ? (short)1 : (short)0,
                    RETROK_ASTERISK or RETROK_KP_MULTIPLY => IsJ2meKeyDown(10) ? (short)1 : (short)0,
                    RETROK_HASH or RETROK_KP_DIVIDE => IsJ2meKeyDown(11) ? (short)1 : (short)0,
                    _ => (short)0
                };
            }

            var b = Bindings;

            if (device == RETRO_DEVICE_ANALOG)
            {
                short padAxis = _gamepad.GetAnalog(index, id);
                if (padAxis != 0) return padAxis;

                if (index == RETRO_DEVICE_INDEX_ANALOG_LEFT)
                {
                    if (id == RETRO_DEVICE_ID_ANALOG_X)
                    {
                        bool l = IsJoypadPressed(b.Left, JOYPAD_LEFT), r = IsJoypadPressed(b.Right, JOYPAD_RIGHT);
                        return l == r ? (short)0 : (l ? (short)-32767 : (short)32767);
                    }
                    if (id == RETRO_DEVICE_ID_ANALOG_Y)
                    {
                        bool u = IsJoypadPressed(b.Up, JOYPAD_UP), d = IsJoypadPressed(b.Down, JOYPAD_DOWN);
                        return u == d ? (short)0 : (u ? (short)-32767 : (short)32767);
                    }
                }
                else if (index == RETRO_DEVICE_INDEX_ANALOG_RIGHT)
                {
                    if (id == RETRO_DEVICE_ID_ANALOG_X)
                    {
                        bool l = IsVkDown(b.RStickLeft), r = IsVkDown(b.RStickRight);
                        return l == r ? (short)0 : (l ? (short)-32767 : (short)32767);
                    }
                    if (id == RETRO_DEVICE_ID_ANALOG_Y)
                    {
                        bool u = IsVkDown(b.RStickUp), d = IsVkDown(b.RStickDown);
                        return u == d ? (short)0 : (u ? (short)-32767 : (short)32767);
                    }
                }
                return 0;
            }

            if (device != RETRO_DEVICE_JOYPAD) return 0;

            return id switch
            {
                JOYPAD_UP => Key(b.Up, JOYPAD_UP),
                JOYPAD_DOWN => Key(b.Down, JOYPAD_DOWN),
                JOYPAD_LEFT => Key(b.Left, JOYPAD_LEFT),
                JOYPAD_RIGHT => Key(b.Right, JOYPAD_RIGHT),
                JOYPAD_A => Key(b.A, JOYPAD_A),
                JOYPAD_B => Key(b.B, JOYPAD_B),
                JOYPAD_X => Key(b.X, JOYPAD_X),
                JOYPAD_Y => Key(b.Y, JOYPAD_Y),
                JOYPAD_L => Key(b.L1, JOYPAD_L),
                JOYPAD_R => Key(b.R1, JOYPAD_R),
                JOYPAD_L2 => Key(b.L2, JOYPAD_L2),
                JOYPAD_R2 => Key(b.R2, JOYPAD_R2),
                JOYPAD_L3 => Key(b.L3, JOYPAD_L3),
                JOYPAD_R3 => Key(b.R3, JOYPAD_R3),
                JOYPAD_START => Key(b.Start, JOYPAD_START),
                JOYPAD_SELECT => Key(b.Select, JOYPAD_SELECT),
                _ => (short)0
            };
        }

        public void Dispose() => Stop();

        private sealed unsafe class WaveOutAudioPlayer : IDisposable
        {
            private const uint WAVE_MAPPER = unchecked((uint)-1), WHDR_DONE = 1, WHDR_INQUEUE = 0x10;
            private const int BUFFER_COUNT = 8;

            [StructLayout(LayoutKind.Sequential, Pack = 1)]
            private struct WaveFormatEx { public ushort wFormatTag, nChannels; public uint nSamplesPerSec, nAvgBytesPerSec; public ushort nBlockAlign, wBitsPerSample, cbSize; }

            [StructLayout(LayoutKind.Sequential)]
            private struct WaveHdr { public IntPtr lpData; public uint dwBufferLength, dwBytesRecorded; public IntPtr dwUser; public uint dwFlags, dwLoops; public IntPtr lpNext, reserved; }

            [DllImport("winmm.dll")] private static extern uint waveOutOpen(out IntPtr h, uint dev, ref WaveFormatEx fmt, IntPtr cb, IntPtr inst, uint flags);
            [DllImport("winmm.dll")] private static extern uint waveOutPrepareHeader(IntPtr h, IntPtr hdr, uint sz);
            [DllImport("winmm.dll")] private static extern uint waveOutUnprepareHeader(IntPtr h, IntPtr hdr, uint sz);
            [DllImport("winmm.dll")] private static extern uint waveOutWrite(IntPtr h, IntPtr hdr, uint sz);
            [DllImport("winmm.dll")] private static extern uint waveOutPause(IntPtr h);
            [DllImport("winmm.dll")] private static extern uint waveOutRestart(IntPtr h);
            [DllImport("winmm.dll")] private static extern uint waveOutReset(IntPtr h);
            [DllImport("winmm.dll")] private static extern uint waveOutClose(IntPtr h);

            private readonly object _lock = new();
            private IntPtr _hWaveOut = IntPtr.Zero;
            private readonly IntPtr[] _headers = new IntPtr[BUFFER_COUNT], _buffers = new IntPtr[BUFFER_COUNT];
            private readonly short[] _staging;
            private readonly int _chunkSamples, _chunkBytes;
            private int _stagingPos, _nextBufferIndex;
            private bool _disposed;
            public volatile bool IsMuted;
            public float Volume = 0.85f;

            public WaveOutAudioPlayer(uint sampleRate)
            {
                _chunkSamples = Math.Clamp((int)(sampleRate / 50), 512, 2048) * 2;
                _chunkBytes = _chunkSamples * sizeof(short);
                _staging = new short[_chunkSamples];
                var fmt = new WaveFormatEx { wFormatTag = 1, nChannels = 2, nSamplesPerSec = sampleRate, wBitsPerSample = 16, nBlockAlign = 4, nAvgBytesPerSec = sampleRate * 4 };
                if (waveOutOpen(out _hWaveOut, WAVE_MAPPER, ref fmt, IntPtr.Zero, IntPtr.Zero, 0) != 0 || _hWaveOut == IntPtr.Zero) { _hWaveOut = IntPtr.Zero; return; }
                uint hdrSize = (uint)sizeof(WaveHdr);
                for (int i = 0; i < BUFFER_COUNT; i++)
                {
                    _buffers[i] = Marshal.AllocHGlobal(_chunkBytes);
                    _headers[i] = Marshal.AllocHGlobal((int)hdrSize);
                    *(WaveHdr*)_headers[i] = new WaveHdr { lpData = _buffers[i], dwBufferLength = (uint)_chunkBytes };
                    waveOutPrepareHeader(_hWaveOut, _headers[i], hdrSize);
                }
            }

            public void SetPaused(bool paused) { lock (_lock) { if (!_disposed && _hWaveOut != IntPtr.Zero) _ = paused ? waveOutPause(_hWaveOut) : waveOutRestart(_hWaveOut); } }

            public void PushSingleSample(short left, short right)
            {
                lock (_lock)
                {
                    if (_disposed || _hWaveOut == IntPtr.Zero) return;
                    float vol = IsMuted ? 0f : Volume;
                    _staging[_stagingPos++] = (short)(left * vol);
                    _staging[_stagingPos++] = (short)(right * vol);
                    if (_stagingPos >= _chunkSamples) { SubmitChunkLocked(); _stagingPos = 0; }
                }
            }

            public void PushSamples(short* data, int frameCount)
            {
                lock (_lock)
                {
                    if (_disposed || _hWaveOut == IntPtr.Zero) return;
                    int total = frameCount * 2, offset = 0;
                    float vol = IsMuted ? 0f : Volume;
                    while (offset < total)
                    {
                        int n = Math.Min(_chunkSamples - _stagingPos, total - offset);
                        if (vol <= 0.001f) Array.Clear(_staging, _stagingPos, n);
                        else if (vol >= 0.999f) Marshal.Copy((IntPtr)(data + offset), _staging, _stagingPos, n);
                        else for (int i = 0; i < n; i++) _staging[_stagingPos + i] = (short)(data[offset + i] * vol);
                        _stagingPos += n; offset += n;
                        if (_stagingPos >= _chunkSamples) { SubmitChunkLocked(); _stagingPos = 0; }
                    }
                }
            }

            private void SubmitChunkLocked()
            {
                int slot = -1;
                for (int i = 0; i < BUFFER_COUNT; i++)
                {
                    int idx = (_nextBufferIndex + i) % BUFFER_COUNT;
                    if ((((WaveHdr*)_headers[idx])->dwFlags & WHDR_INQUEUE) == 0) { slot = idx; break; }
                }
                if (slot == -1) return;
                _nextBufferIndex = (slot + 1) % BUFFER_COUNT;
                WaveHdr* hdr = (WaveHdr*)_headers[slot];
                Marshal.Copy(_staging, 0, hdr->lpData, _chunkSamples);
                hdr->dwBufferLength = (uint)_chunkBytes;
                hdr->dwFlags &= ~WHDR_DONE;
                waveOutWrite(_hWaveOut, _headers[slot], (uint)sizeof(WaveHdr));
            }

            public void Dispose()
            {
                lock (_lock)
                {
                    if (_disposed) return;
                    _disposed = true;
                    if (_hWaveOut != IntPtr.Zero)
                    {
                        waveOutReset(_hWaveOut);
                        uint hdrSize = (uint)sizeof(WaveHdr);
                        for (int i = 0; i < BUFFER_COUNT; i++)
                        {
                            if (_headers[i] != IntPtr.Zero) { waveOutUnprepareHeader(_hWaveOut, _headers[i], hdrSize); Marshal.FreeHGlobal(_headers[i]); _headers[i] = IntPtr.Zero; }
                            if (_buffers[i] != IntPtr.Zero) { Marshal.FreeHGlobal(_buffers[i]); _buffers[i] = IntPtr.Zero; }
                        }
                        waveOutClose(_hWaveOut);
                        _hWaveOut = IntPtr.Zero;
                    }
                }
            }
        }
    }
}