using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace GreyEmu
{
    public sealed class RomEntry : INotifyPropertyChanged
    {
        private ImageSource? _coverImage;
        private bool _isSelected, _isFavorite;
        private string _platform = string.Empty, _coreName = string.Empty, _coreDllName = string.Empty;
        private Brush _accentBrush = SystemCatalog.CreateBrush("#FF453A");

        public string FilePath { get; init; } = string.Empty;
        public string DisplayName { get; init; } = string.Empty;
        public long LastPlayedUtc { get; set; }

        public bool IsFavorite
        {
            get => _isFavorite;
            set
            {
                if (_isFavorite != value)
                {
                    _isFavorite = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(FavoriteMenuHeader));
                    OnPropertyChanged(nameof(FavoriteBadgeVisibility));
                }
            }
        }
        public string FavoriteMenuHeader => IsFavorite ? "☆  Remove from Favorites" : "★  Add to Favorites";
        public Visibility FavoriteBadgeVisibility => IsFavorite ? Visibility.Visible : Visibility.Collapsed;

        public string J2meResolution { get; set; } = "240x320";
        public bool J2meResAutoDetected { get; set; }
        public string J2mePhoneLayout { get; set; } = "Standard";
        public string J2meFps { get; set; } = "Auto";
        public string J2mePointerMode { get; set; } = "Touch";
        public bool J2meRotate { get; set; }
        public bool J2meSound { get; set; } = true;
        public string GpuRenderer { get; set; } = "Auto";

        public string Platform
        {
            get => _platform;
            set { if (_platform != value) { _platform = value; OnPropertyChanged(); OnPropertyChanged(nameof(CoreLabel)); } }
        }
        public string CoreName { get => _coreName; set { if (_coreName != value) { _coreName = value; OnPropertyChanged(); OnPropertyChanged(nameof(CoreLabel)); } } }
        public string CoreDllName { get => _coreDllName; set { if (_coreDllName != value) { _coreDllName = value; OnPropertyChanged(); } } }
        public Brush AccentBrush { get => _accentBrush; set { _accentBrush = value; OnPropertyChanged(); } }
        public string CoreLabel => Platform == "J2ME" ? $"J2ME • {J2meResolution}" : $"{Platform} • {CoreName}";

        public ImageSource? CoverImage { get => _coverImage; set { _coverImage = value; OnPropertyChanged(); } }
        public bool IsSelected { get => _isSelected; set { if (_isSelected != value) { _isSelected = value; OnPropertyChanged(); } } }

        public void NotifyLabelChanged() => OnPropertyChanged(nameof(CoreLabel));
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public sealed class CheatEntry : INotifyPropertyChanged
    {
        private bool _enabled = true;
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public bool Enabled { get => _enabled; set { if (_enabled != value) { _enabled = value; OnPropertyChanged(); OnPropertyChanged(nameof(StatusText)); OnPropertyChanged(nameof(StatusBrush)); } } }
        public string StatusText => Enabled ? "ON" : "OFF";
        public Brush StatusBrush => SystemCatalog.CreateBrush(Enabled ? "#30D158" : "#8E8E93");
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public sealed class KeyBindingRow : INotifyPropertyChanged
    {
        private int _virtualKey;
        private bool _isEditMode, _isListening;
        public string ActionId { get; init; } = string.Empty;
        public string Category { get; init; } = string.Empty;
        public string Label { get; init; } = string.Empty;
        public string CoresHint { get; init; } = string.Empty;
        public int VirtualKey { get => _virtualKey; set { _virtualKey = value; NotifyAll(); } }
        public bool IsEditMode { get => _isEditMode; set { _isEditMode = value; NotifyAll(); } }
        public bool IsListening { get => _isListening; set { _isListening = value; NotifyAll(); } }
        public string KeyDisplay => IsListening ? "Press Key..." : KeyBindingsConfig.FormatVirtualKey(VirtualKey);
        public Brush KeyBrush => SystemCatalog.CreateBrush(IsListening ? "#FF5449" : (IsEditMode ? "#64D2FF" : "#F5F5F7"));
        private void NotifyAll() { OnPropertyChanged(nameof(VirtualKey)); OnPropertyChanged(nameof(IsEditMode)); OnPropertyChanged(nameof(IsListening)); OnPropertyChanged(nameof(KeyDisplay)); OnPropertyChanged(nameof(KeyBrush)); }
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public sealed class SavedRomItem
    {
        public string FilePath { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Platform { get; set; } = string.Empty;
        public string CoreName { get; set; } = string.Empty;
        public string CoreDllName { get; set; } = string.Empty;
        public string AccentHex { get; set; } = "#FF453A";
        public bool IsFavorite { get; set; }
        public long LastPlayedUtc { get; set; }
        public string? J2meResolution { get; set; }
        public bool J2meResAutoDetected { get; set; }
        public string? J2mePhoneLayout { get; set; }
        public string? J2meFps { get; set; }
        public string? J2mePointerMode { get; set; }
        public bool J2meRotate { get; set; }
        public bool J2meSound { get; set; } = true;
        public string? GpuRenderer { get; set; }
        public string? XboxGpuRenderer { get; set; }
    }

    public sealed class SavedLibraryData
    {
        public string? SelectedFilePath { get; set; }
        public bool AutoSaveEnabled { get; set; } = true;
        public bool SmoothScaling { get; set; }
        public bool StretchAspect { get; set; }
        public bool HasSeenReleaseGuide { get; set; }
        public KeyBindingsConfig? KeyBindings { get; set; }
        public List<SavedRomItem> Roms { get; set; } = new();
    }

    public partial class MainWindow : Window
    {
        // ================= WIN32 MAXIMIZE WORK-AREA FIX (NEVER OVERLAP TASKBAR) =================

        private const int WM_GETMINMAXINFO = 0x0024;
        private const uint MONITOR_DEFAULTTONEAREST = 0x00000002;

        [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] private struct MINMAXINFO { public POINT ptReserved, ptMaxSize, ptMaxPosition, ptMinTrackSize, ptMaxTrackSize; }
        [StructLayout(LayoutKind.Sequential)] private struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; }

        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);
        [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_GETMINMAXINFO)
            {
                IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
                if (monitor != IntPtr.Zero)
                {
                    var mi = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
                    if (GetMonitorInfo(monitor, ref mi))
                    {
                        var mmi = Marshal.PtrToStructure<MINMAXINFO>(lParam);
                        mmi.ptMaxPosition.X = Math.Abs(mi.rcWork.Left - mi.rcMonitor.Left);
                        mmi.ptMaxPosition.Y = Math.Abs(mi.rcWork.Top - mi.rcMonitor.Top);
                        mmi.ptMaxSize.X = Math.Abs(mi.rcWork.Right - mi.rcWork.Left);
                        mmi.ptMaxSize.Y = Math.Abs(mi.rcWork.Bottom - mi.rcWork.Top);
                        Marshal.StructureToPtr(mmi, lParam, true);
                        handled = true;
                    }
                }
            }
            return IntPtr.Zero;
        }

        // ================= CONSTANTS & FIELDS =================

        private const string BuildbotBaseUrl = "https://buildbot.libretro.com/nightly/windows/x86_64/latest/";
        private const string FreeJ2meReleasesApi = "https://api.github.com/repos/TASEmulators/freej2me-plus/releases?per_page=5";
        private const string AdoptiumJre17Url = "https://api.adoptium.net/v3/binary/latest/17/ga/windows/x64/jre/hotspot/normal/eclipse";

        private static readonly HttpClient _http = CreateHttpClient(TimeSpan.FromSeconds(12));
        private static readonly HttpClient _coreHttp = CreateHttpClient(TimeSpan.FromMinutes(4));
        private static HttpClient CreateHttpClient(TimeSpan timeout) { var c = new HttpClient { Timeout = timeout }; c.DefaultRequestHeaders.UserAgent.ParseAdd("GreyEmu/1.0"); return c; }

        private readonly LibretroEngine _engine;
        private readonly J2meHost _j2meHost;
        private readonly StandaloneHost _standaloneHost;
        private readonly GamepadInput _uiGamepadProbe = new();

        private readonly List<RomEntry> _allRoms = new();
        private readonly ObservableCollection<RomEntry> _filteredRoms = new();
        private readonly ObservableCollection<CheatEntry> _currentCheats = new();

        private readonly List<CoreCatalogItem> _allCoreItems = new();
        private readonly ObservableCollection<CoreCatalogItem> _filteredCoreItems = new();
        private readonly List<DrawerCategoryItem> _allDrawerCategories = new();
        private readonly ObservableCollection<DrawerCategoryItem> _visibleDrawerCategories = new();
        private readonly ObservableCollection<BiosPillItem> _biosPills = new();

        private readonly List<KeyBindingRow> _allKeyRows = new();
        private readonly ObservableCollection<KeyBindingRow> _filteredKeyRows = new();

        private KeyBindingsConfig _bindings = KeyBindingsConfig.CreateDefaultDpad();
        private KeyBindingRow? _listeningRow;
        private BiosPillItem? _pendingDeleteBios;
        private CancellationTokenSource? _batchCts;
        private int _batchDone, _batchTotal;
        private bool _isEditingKeys, _isPopulatingPrep, _iconsLoadingStarted;
        private bool _hasSeenReleaseGuide, _releaseNotesOpenedFromSettings;
        private string _activeKbTab = "All", _coreFilterTab = "All", _coreSearchQuery = string.Empty;

        private RomEntry? _selectedRom, _activeRom;
        private bool _autoSaveEnabled = true, _smoothScaling, _stretchAspect, _isManuallyPaused, _isDownloadingCore;
        private string _activeCategory = "All", _searchQuery = string.Empty;

        private readonly string _coresDir, _systemDir, _ps2BiosDir, _xemuSystemDir, _symbianBiosDir;
        private readonly string _runtimeRootDir, _runtimeJreDir, _iconsDir;
        private readonly string _savesDir, _extractedDir, _coversDir, _statesDir, _cheatsDir, _screenshotsDir, _libraryFile;
        private readonly DispatcherTimer _toastTimer;

        private bool IsAnyGameRunning => _engine.IsRunning || _j2meHost.IsRunning || _standaloneHost.IsRunning;

        private bool IsStandaloneCore(string? coreId) =>
            !string.IsNullOrEmpty(coreId) &&
            _allCoreItems.Any(c => c.CoreId.Equals(coreId, StringComparison.OrdinalIgnoreCase) && c.Kind == CoreEngineKind.Standalone);

        private static string? GetRequiredBiosKey(string? platform) => platform switch
        {
            "PS2" => "ps2",
            "Xbox" => "xbox",
            "Saturn" => "saturn",
            "Sega CD" => "segacd",
            "FDS" => "fds",
            "A5200" => "atari5200",
            _ => null
        };

        public MainWindow()
        {
            InitializeComponent();
            Loaded += async (_, _) => await UpdateChecker.EnforceLatestVersionAsync();

            SourceInitialized += (_, _) =>
            {
                if (PresentationSource.FromVisual(this) is HwndSource source)
                    source.AddHook(WndProc);
            };

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _coresDir = Path.Combine(baseDir, "Cores");
            _systemDir = Path.Combine(baseDir, "System");
            _ps2BiosDir = Path.Combine(_systemDir, "pcsx2", "bios");
            _xemuSystemDir = Path.Combine(_systemDir, "xemu");
            _symbianBiosDir = Path.Combine(_systemDir, "symbian");
            _runtimeRootDir = Path.Combine(baseDir, "Runtime");
            _runtimeJreDir = Path.Combine(_runtimeRootDir, "jre");
            _iconsDir = Path.Combine(baseDir, "Assets", "SystemIcons");
            _savesDir = Path.Combine(baseDir, "Saves");
            _extractedDir = Path.Combine(baseDir, "ExtractedRoms");
            _coversDir = Path.Combine(baseDir, "Covers");
            _statesDir = Path.Combine(baseDir, "States");
            _cheatsDir = Path.Combine(baseDir, "Cheats");
            _screenshotsDir = Path.Combine(baseDir, "Screenshots");
            _libraryFile = Path.Combine(baseDir, "library.json");

            EnsureAppDirectories();

            _engine = new LibretroEngine(Dispatcher);
            _engine.FrameReady += bitmap => GameScreen.Source = bitmap;
            _engine.RuntimeError += msg => { StopGame(); MessageBox.Show(msg, "GREY.EMU", MessageBoxButton.OK, MessageBoxImage.Warning); };

            _j2meHost = new J2meHost(this, J2meWin7ClientSlot, IsAnyModalOverlayOpen);
            _j2meHost.Exited += () => Dispatcher.InvokeAsync(() =>
            {
                if (_activeRom?.Platform == "J2ME")
                {
                    _activeRom = null;
                    J2meWin7Frame.Visibility = Visibility.Collapsed;
                    J2meKeypadPanel.Visibility = Visibility.Collapsed;
                    ResetPlayStopUiToIdle();
                    ApplyLibraryFilter();
                }
            });

            _standaloneHost = new StandaloneHost(this, GameViewportGrid, IsAnyModalOverlayOpen);
            _standaloneHost.StatusChanged += msg => ShowToast(msg);
            _standaloneHost.Exited += () => Dispatcher.InvokeAsync(() =>
            {
                if (_activeRom != null && IsStandaloneCore(_activeRom.CoreDllName))
                {
                    _activeRom = null;
                    StandaloneBootingPanel.Visibility = Visibility.Collapsed;
                    J2meWin7Frame.Visibility = Visibility.Collapsed;
                    ResetPlayStopUiToIdle();
                    ApplyLibraryFilter();
                }
            });

            LocationChanged += (_, _) => SyncDockedHosts();
            SizeChanged += (_, _) => { UpdateJ2meWin7FrameLayout(); _standaloneHost.SyncBounds(); };
            Activated += (_, _) => SyncDockedHosts();

            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.8) };
            _toastTimer.Tick += (_, _) => { _toastTimer.Stop(); ToastBanner.Visibility = Visibility.Collapsed; };

            InitCatalogs();
            InitKeyBindingCatalog();
            InitPrepCombos();

            RomGridControl.ItemsSource = _filteredRoms;
            CheatListControl.ItemsSource = _currentCheats;
            CoreListControl.ItemsSource = _filteredCoreItems;
            ReleaseCoresListControl.ItemsSource = _allCoreItems;
            DrawerCategoryListControl.ItemsSource = _visibleDrawerCategories;
            BiosPillsControl.ItemsSource = _biosPills;
            KeyBindingsListControl.ItemsSource = _filteredKeyRows;

            LoadSavedLibrary();
            ApplyVideoSettingsToUI();
            ApplyKeyBindingsToEngineAndUI();
            RefreshCoreStatuses(forceFilterRebuild: true);
            UpdateLibraryVisibility();
            _ = LoadAllSystemIconsAsync();

            if (!_hasSeenReleaseGuide)
            {
                _releaseNotesOpenedFromSettings = false;
                ReleaseNotesOverlay.Visibility = Visibility.Visible;
            }
        }

        private void EnsureAppDirectories()
        {
            foreach (var d in new[] { _coresDir, _systemDir, _ps2BiosDir, _xemuSystemDir, _symbianBiosDir, _runtimeRootDir, _runtimeJreDir, _iconsDir, _savesDir, _extractedDir, _coversDir, _statesDir, _cheatsDir, _screenshotsDir })
                Directory.CreateDirectory(d);
        }

        private void InitCatalogs()
        {
            _allCoreItems.Clear();
            _allCoreItems.AddRange(SystemCatalog.CreateCoreCatalog());

            _allDrawerCategories.Clear();
            _allDrawerCategories.AddRange(SystemCatalog.CreateAllDrawerCategories());

            _biosPills.Clear();
            foreach (var p in SystemCatalog.CreateBiosPills()) _biosPills.Add(p);
        }

        private async Task LoadAllSystemIconsAsync()
        {
            if (_iconsLoadingStarted) return;
            _iconsLoadingStarted = true;

            var coreTasks = _allCoreItems.Select(async item =>
            {
                var bmp = await SystemCatalog.LoadSystemIconAsync(_http, _iconsDir, item.IconCandidates, 128);
                if (bmp != null) await Dispatcher.InvokeAsync(() => item.IconImage = bmp);
            });

            var drawerTasks = _allDrawerCategories
                .Where(c => c.IconCandidates.Length > 0)
                .Select(async cat =>
                {
                    var bmp = await SystemCatalog.LoadSystemIconAsync(_http, _iconsDir, cat.IconCandidates, 48);
                    if (bmp != null) await Dispatcher.InvokeAsync(() => cat.IconImage = bmp);
                });

            await Task.WhenAll(coreTasks.Concat(drawerTasks));
        }

        private void SyncDockedHosts(bool force = false)
        {
            _j2meHost.SyncBounds(forceFrameChanged: force);
            _standaloneHost.SyncBounds(forceFrameChanged: force);
        }

        private void ShowToast(string message, bool isWarning = false)
        {
            ToastText.Text = isWarning ? $"⚠  {message}" : message;
            ToastBanner.Background = SystemCatalog.CreateBrush(isWarning ? "#F22A1215" : "#EB18181E");
            ToastBanner.BorderBrush = SystemCatalog.CreateBrush(isWarning ? "#FF5449" : "#28FFFFFF");
            ToastText.Foreground = SystemCatalog.CreateBrush(isWarning ? "#FF8A80" : "#F5F5F7");
            ToastBanner.Visibility = Visibility.Visible;
            _toastTimer.Stop();
            _toastTimer.Interval = TimeSpan.FromSeconds(isWarning ? 4.2 : 2.8);
            _toastTimer.Start();
        }

        private bool IsAnyModalOverlayOpen() =>
            SettingsOverlay.Visibility == Visibility.Visible ||
            ResetAppOverlay.Visibility == Visibility.Visible ||
            ReleaseNotesOverlay.Visibility == Visibility.Visible ||
            KeyBindingsOverlay.Visibility == Visibility.Visible ||
            CoreManagerOverlay.Visibility == Visibility.Visible ||
            ConfirmDeleteBiosOverlay.Visibility == Visibility.Visible ||
            PrepOverlay.Visibility == Visibility.Visible ||
            DuplicateOverlay.Visibility == Visibility.Visible ||
            SaveSlotOverlay.Visibility == Visibility.Visible ||
            AddDropdownMenu.Visibility == Visibility.Visible;

        // ================= RELEASE GUIDE (1ST LAUNCH / RESET / '?' IN SETTINGS) =================

        private void OpenReleaseNotesFromSettings_Click(object sender, RoutedEventArgs e)
        {
            _releaseNotesOpenedFromSettings = true;
            SettingsOverlay.Visibility = Visibility.Collapsed;
            ReleaseNotesOverlay.Visibility = Visibility.Visible;
            SyncDockedHosts();
        }

        private void CloseReleaseNotes_Click(object sender, RoutedEventArgs e)
        {
            ReleaseNotesOverlay.Visibility = Visibility.Collapsed;
            if (!_hasSeenReleaseGuide)
            {
                _hasSeenReleaseGuide = true;
                SaveLibrary();
            }

            if (_releaseNotesOpenedFromSettings)
            {
                _releaseNotesOpenedFromSettings = false;
                SettingsOverlay.Visibility = Visibility.Visible;
            }
            else if (_engine.IsRunning)
            {
                _engine.IsPaused = _isManuallyPaused;
                PausedOverlay.Visibility = _isManuallyPaused ? Visibility.Visible : Visibility.Collapsed;
            }
            SyncDockedHosts();
        }

        private void ReleaseOpenCoreManager_Click(object sender, RoutedEventArgs e)
        {
            _releaseNotesOpenedFromSettings = false;
            ReleaseNotesOverlay.Visibility = Visibility.Collapsed;
            if (!_hasSeenReleaseGuide)
            {
                _hasSeenReleaseGuide = true;
                SaveLibrary();
            }
            OpenCoreManager_Click(sender, e);
        }

        private void OpenScreenshotsFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Directory.CreateDirectory(_screenshotsDir);
                Process.Start(new ProcessStartInfo("explorer.exe", _screenshotsDir) { UseShellExecute = true });
            }
            catch { }
        }

        // ================= RESET APP (LIBRARY / FACTORY) =================

        private void OpenResetApp_Click(object sender, RoutedEventArgs e)
        {
            if (_isDownloadingCore || _allCoreItems.Any(c => c.IsBusy))
            {
                ShowToast("Wait for active core downloads to finish before resetting", isWarning: true);
                return;
            }

            SettingsOverlay.Visibility = Visibility.Collapsed;
            ResetAppOverlay.Visibility = Visibility.Visible;
            SyncDockedHosts();
        }

        private void CloseResetApp_Click(object sender, RoutedEventArgs e)
        {
            ResetAppOverlay.Visibility = Visibility.Collapsed;
            SettingsOverlay.Visibility = Visibility.Visible;
            SyncDockedHosts();
        }

        private void ResetLibraryOnly_Click(object sender, RoutedEventArgs e) => PerformAppReset(factoryReset: false);
        private void ResetFactoryAll_Click(object sender, RoutedEventArgs e) => PerformAppReset(factoryReset: true);

        private void PerformAppReset(bool factoryReset)
        {
            _batchCts?.Cancel();

            _isManuallyPaused = false;
            PausedOverlay.Visibility = SaveSlotOverlay.Visibility = J2meWin7Frame.Visibility = J2meKeypadPanel.Visibility = StandaloneBootingPanel.Visibility = Visibility.Collapsed;
            _standaloneHost.Stop();
            _j2meHost.Stop();
            _engine.Stop();
            _activeRom = null;
            GameScreen.Source = null;
            ResetPlayStopUiToIdle();

            _allRoms.Clear();
            _filteredRoms.Clear();
            _currentCheats.Clear();
            _selectedRom = null;
            _activeCategory = "All";
            _searchQuery = string.Empty;
            _coreFilterTab = "All";
            _coreSearchQuery = string.Empty;
            if (LibrarySearchBox != null) LibrarySearchBox.Text = string.Empty;
            if (CoreSearchBox != null) CoreSearchBox.Text = string.Empty;

            _autoSaveEnabled = true;
            _smoothScaling = false;
            _stretchAspect = false;
            _hasSeenReleaseGuide = false;
            _releaseNotesOpenedFromSettings = false;
            _bindings = KeyBindingsConfig.CreateDefaultDpad();

            _engine.SpeedMultiplier = 1.0;
            SpeedToggleText.Text = "1x";
            SpeedChipBar.Visibility = Visibility.Collapsed;

            _engine.IsMuted = false;
            _engine.Volume = 0.85f;
            _j2meHost.SetAudio(0.85f, false);
            _standaloneHost.SetAudio(0.85f, false);
            SoundOnIcon.Visibility = Visibility.Visible;
            SoundOffIcon.Visibility = Visibility.Collapsed;
            MuteLabelText.Text = "On";
            MuteLabelText.Foreground = SystemCatalog.CreateBrush("#F2F2F7");
            VolumeSlider.Value = 85;
            VolumePercentText.Text = "85%";

            TryDeleteFile(_libraryFile);
            ClearDirectorySafe(_savesDir);
            ClearDirectorySafe(_statesDir);
            ClearDirectorySafe(_cheatsDir);
            ClearDirectorySafe(_extractedDir);
            ClearDirectorySafe(_coversDir);

            if (factoryReset)
            {
                ClearDirectorySafe(_coresDir);
                ClearDirectorySafe(_systemDir);
                ClearDirectorySafe(_runtimeRootDir);
                foreach (var item in _allCoreItems)
                {
                    item.IsInstalled = false;
                    item.CustomStatus = null;
                }
            }

            EnsureAppDirectories();

            ResetAppOverlay.Visibility = Visibility.Collapsed;
            SettingsOverlay.Visibility = Visibility.Collapsed;
            PrepOverlay.Visibility = Visibility.Collapsed;
            CoreManagerOverlay.Visibility = Visibility.Collapsed;

            ApplyVideoSettingsToUI();
            ApplyKeyBindingsToEngineAndUI();
            RefreshCoreStatuses(forceFilterRebuild: true);
            ApplyLibraryFilter();
            UpdatePauseUI();
            UpdateLibraryVisibility();

            ReleaseNotesOverlay.Visibility = Visibility.Visible;

            ShowToast(factoryReset
                ? "Factory Reset complete — GREY.EMU restored to fresh state ✓"
                : "Library & settings reset (cores and BIOS kept) ✓");
        }

        private static void ClearDirectorySafe(string dir)
        {
            if (!Directory.Exists(dir)) return;
            try
            {
                foreach (string file in Directory.EnumerateFiles(dir, "*", SearchOption.TopDirectoryOnly))
                    TryDeleteFile(file);
                foreach (string sub in Directory.EnumerateDirectories(dir, "*", SearchOption.TopDirectoryOnly))
                {
                    try { Directory.Delete(sub, true); } catch { }
                }
            }
            catch { }
        }

        // ================= VIDEO FILTER, ASPECT RATIO & SCREENSHOT =================

        private void ApplyVideoSettingsToUI()
        {
            RenderOptions.SetBitmapScalingMode(GameScreen, _smoothScaling ? BitmapScalingMode.HighQuality : BitmapScalingMode.NearestNeighbor);
            GameScreen.Stretch = _stretchAspect ? Stretch.Fill : Stretch.Uniform;

            if (VideoFilterBtn != null)
            {
                VideoFilterBtn.Content = _smoothScaling ? "Pixels: Smooth" : "Pixels: Sharp";
                VideoFilterBtn.Foreground = SystemCatalog.CreateBrush(_smoothScaling ? "#30D158" : "#64D2FF");
            }
            if (AspectRatioBtn != null)
            {
                AspectRatioBtn.Content = _stretchAspect ? "Aspect: Stretch" : "Aspect: Fit";
                AspectRatioBtn.Foreground = SystemCatalog.CreateBrush(_stretchAspect ? "#FFD452" : "#F5F5F7");
            }
        }

        private void VideoFilterToggle_Click(object sender, RoutedEventArgs e) { _smoothScaling = !_smoothScaling; ApplyVideoSettingsToUI(); SaveLibrary(); }
        private void AspectRatioToggle_Click(object sender, RoutedEventArgs e) { _stretchAspect = !_stretchAspect; ApplyVideoSettingsToUI(); SaveLibrary(); }
        private void ScreenshotBtn_Click(object sender, RoutedEventArgs e) => CaptureGameScreenshot();

        private void CaptureGameScreenshot()
        {
            if (!IsAnyGameRunning || _activeRom == null) return;
            string safeKey = GetSafeGameKey(_activeRom);
            string fileName = $"{safeKey}_{DateTime.Now:yyyyMMdd_HHmmss}.png";
            string fullPath = Path.Combine(_screenshotsDir, fileName);

            bool ok; string err;
            if (_standaloneHost.IsRunning) ok = _standaloneHost.CaptureScreenshot(fullPath, out err);
            else if (_j2meHost.IsRunning) ok = _j2meHost.CaptureScreenshot(fullPath, out err);
            else ok = _engine.SaveScreenshot(fullPath, out err);

            ShowToast(ok ? $"Screenshot saved: {fileName}" : $"Screenshot failed: {err}", isWarning: !ok);
        }

        // ================= RIGHT-SIDE HOVER FLOATING SYSTEMS DRAWER =================

        private void RightCoresHoverZone_MouseEnter(object sender, MouseEventArgs e)
        {
            if (IsAnyGameRunning) return;
            RightCoresPeekTab.Visibility = Visibility.Collapsed;
            RightCoresFloatingPanel.Visibility = Visibility.Visible;
        }

        private void RightCoresHoverZone_MouseLeave(object sender, MouseEventArgs e)
        {
            RightCoresFloatingPanel.Visibility = Visibility.Collapsed;
            RightCoresPeekTab.Visibility = Visibility.Visible;
        }

        private void ClearCategoryFilter_Click(object sender, RoutedEventArgs e)
        {
            _activeCategory = "All";
            UpdateCategoryPillStyles();
            ApplyLibraryFilter();
        }

        // ================= J2ME & STANDALONE GPU OPTIONS =================

        private void InitPrepCombos()
        {
            J2meResCombo.ItemsSource = J2meHost.Resolutions;
            J2mePhoneCombo.ItemsSource = J2meHost.PhoneLayouts;
            J2meFpsCombo.ItemsSource = J2meHost.FpsOptions;
            J2mePointerCombo.ItemsSource = J2meHost.PointerOptions;
            StandaloneGpuCombo.ItemsSource = StandaloneHost.GpuRenderers;
        }

        private void StandaloneOption_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_isPopulatingPrep || _selectedRom == null) return;
            if (StandaloneGpuCombo.SelectedItem is string gpu)
            {
                _selectedRom.GpuRenderer = gpu;
                SaveLibrary();
            }
        }

        private void UpdateJ2meWin7FrameLayout(bool syncNow = true)
        {
            if (!_j2meHost.IsRunning || _activeRom == null || _activeRom.Platform != "J2ME") return;
            double vpW = GameViewportGrid.ActualWidth, vpH = GameViewportGrid.ActualHeight;
            if (vpW <= 40 || vpH <= 40) return;

            bool keypadOpen = J2meKeypadPanel.Visibility == Visibility.Visible;
            var (cw, ch) = J2meHost.ComputeWin7ClientSize(vpW, vpH, _activeRom.J2meResolution, _activeRom.J2meRotate, keypadOpen);
            J2meWin7ClientSlot.Width = cw;
            J2meWin7ClientSlot.Height = ch;
            J2meWin7Frame.Width = cw + 17;
            J2meWin7Frame.Margin = new Thickness(0, 0, keypadOpen ? 224 : 0, 0);

            if (syncNow)
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => _j2meHost.SyncBounds(forceFrameChanged: true)));
        }

        private void GameViewportGrid_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateJ2meWin7FrameLayout();
            if (_standaloneHost.IsRunning)
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => { UpdateJ2meWin7FrameLayout(); _standaloneHost.SyncBounds(forceFrameChanged: true); }));
        }

        private void J2meWin7TitleBar_MouseDown(object sender, MouseButtonEventArgs e) { if (e.ClickCount == 2) ToggleMaximize(); else _j2meHost.FocusWindow(); }
        private void J2meWin7Close_Click(object sender, RoutedEventArgs e) => StopGame();

        private void TryExtractJ2meIcon(RomEntry rom, string? iconEntryPath)
        {
            string localCover = GetLocalCoverPath(rom);
            if (File.Exists(localCover)) return;
            try
            {
                using var archive = ZipFile.OpenRead(rom.FilePath);
                ZipArchiveEntry? entry = null;
                if (!string.IsNullOrWhiteSpace(iconEntryPath))
                    entry = archive.Entries.FirstOrDefault(e => e.FullName.TrimStart('/').Equals(iconEntryPath, StringComparison.OrdinalIgnoreCase));
                entry ??= archive.Entries.FirstOrDefault(e => e.Name.Equals("icon.png", StringComparison.OrdinalIgnoreCase) || e.Name.Equals("i.png", StringComparison.OrdinalIgnoreCase));
                if (entry == null) return;

                using var ms = new MemoryStream();
                using (var es = entry.Open()) es.CopyTo(ms);
                byte[] bytes = ms.ToArray();
                if (bytes.Length < 64) return;
                File.WriteAllBytes(localCover, bytes);
                var bmp = LoadFrozenBitmapFromBytes(bytes);
                if (bmp != null) rom.CoverImage = bmp;
            }
            catch { }
        }

        private void J2meOption_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (_isPopulatingPrep || _selectedRom == null || _selectedRom.Platform != "J2ME") return;
            if (J2meResCombo.SelectedItem is string res && !res.Equals(_selectedRom.J2meResolution, StringComparison.OrdinalIgnoreCase))
            {
                _selectedRom.J2meResolution = res;
                _selectedRom.J2meResAutoDetected = false;
                J2meResDetectedBadge.Text = "Custom Resolution Selected";
                J2meResDetectedBadge.Foreground = SystemCatalog.CreateBrush("#64D2FF");
                _selectedRom.NotifyLabelChanged();
                PrepGameSub.Text = _selectedRom.CoreLabel;
                UpdateBottomStatusReadout();
            }
            if (J2mePhoneCombo.SelectedItem is string phone) _selectedRom.J2mePhoneLayout = phone;
            if (J2meFpsCombo.SelectedItem is string fps) _selectedRom.J2meFps = fps;
            if (J2mePointerCombo.SelectedItem is string ptr) _selectedRom.J2mePointerMode = ptr;
            SaveLibrary();
        }

        private void J2meRotateToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRom == null || _selectedRom.Platform != "J2ME") return;
            _selectedRom.J2meRotate = !_selectedRom.J2meRotate;
            UpdateJ2meToggleButtons(_selectedRom);
            SaveLibrary();
        }

        private void J2meSoundToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRom == null || _selectedRom.Platform != "J2ME") return;
            _selectedRom.J2meSound = !_selectedRom.J2meSound;
            UpdateJ2meToggleButtons(_selectedRom);
            SaveLibrary();
        }

        private void UpdateJ2meToggleButtons(RomEntry rom)
        {
            J2meRotateBtn.Content = rom.J2meRotate ? "Rotate: ON" : "Rotate: OFF";
            J2meRotateBtn.Foreground = SystemCatalog.CreateBrush(rom.J2meRotate ? "#64D2FF" : "#D1D1D6");
            J2meSoundBtn.Content = rom.J2meSound ? "Sound: ON" : "Sound: OFF";
            J2meSoundBtn.Foreground = SystemCatalog.CreateBrush(rom.J2meSound ? "#30D158" : "#8E8E93");
        }

        private void J2meKeypadToggle_Click(object sender, RoutedEventArgs e)
        {
            if (!_j2meHost.IsRunning) return;
            J2meKeypadPanel.Visibility = J2meKeypadPanel.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
            UpdateJ2meWin7FrameLayout();
        }

        private void VirtualKey_Down(object sender, MouseButtonEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string tag) return;
            btn.CaptureMouse();
            if (_j2meHost.IsRunning) _j2meHost.SendVirtualKey(tag, true);
            else ApplyVirtualKeyTag(tag, true);
        }

        private void VirtualKey_Up(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string tag) return;
            if (_j2meHost.IsRunning) _j2meHost.SendVirtualKey(tag, false);
            else ApplyVirtualKeyTag(tag, false);
            if (btn.IsMouseCaptured) btn.ReleaseMouseCapture();
        }

        private void ApplyVirtualKeyTag(string tag, bool pressed)
        {
            if (tag.StartsWith("J:") && uint.TryParse(tag[2..], out uint joyId)) _engine.SetVirtualJoypad(joyId, pressed);
            else if (tag.StartsWith("K:") && int.TryParse(tag[2..], out int keyIdx)) _engine.SetVirtualJ2meKey(keyIdx, pressed);
        }

        // ================= KEY BINDINGS CATALOG & EDIT =================

        private void InitKeyBindingCatalog()
        {
            _allKeyRows.Clear();
            _allKeyRows.Add(new KeyBindingRow { ActionId = "Up", Category = "Console", Label = "Move Up / D-Pad Up", CoresHint = "All Consoles • PS1/PS2 Left Stick Up • J2ME Nav" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "Down", Category = "Console", Label = "Move Down / D-Pad Down", CoresHint = "All Consoles • PS1/PS2 Left Stick Down • J2ME Nav" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "Left", Category = "Console", Label = "Move Left / D-Pad Left", CoresHint = "All Consoles • PS1/PS2 Left Stick Left • J2ME Nav" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "Right", Category = "Console", Label = "Move Right / D-Pad Right", CoresHint = "All Consoles • PS1/PS2 Left Stick Right • J2ME Nav" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "A", Category = "Console", Label = "A / Circle (East)", CoresHint = "NES, SNES, GBA, GB/GBC, NDS, PS1/PS2 ○, Sega, Arcade, Atari, NGP, WS, PCE" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "B", Category = "Console", Label = "B / Cross (South)", CoresHint = "NES, SNES, GBA, GB/GBC, NDS, PS1/PS2 ×, Sega, Arcade, Atari, NGP, WS" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "X", Category = "Console", Label = "X / Triangle (North)", CoresHint = "SNES, NDS, PS1/PS2 △, Sega, Arcade" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "Y", Category = "Console", Label = "Y / Square (West)", CoresHint = "SNES, NDS, PS1/PS2 □, Sega, Arcade" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "L1", Category = "Console", Label = "L / L1 Shoulder", CoresHint = "SNES, GBA, NDS, PS1/PS2 L1, Sega, Arcade" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "R1", Category = "Console", Label = "R / R1 Shoulder", CoresHint = "SNES, GBA, NDS, PS1/PS2 R1, Sega, Arcade" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "Start", Category = "Console", Label = "Start / Run", CoresHint = "All Consoles • PS1/PS2 Start • Arcade Start • PCE Run" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "Select", Category = "Console", Label = "Select / Coin", CoresHint = "NES, SNES, GBA, GB/GBC, NDS, PS1/PS2 Select • Arcade Insert Coin" });

            _allKeyRows.Add(new KeyBindingRow { ActionId = "L2", Category = "PS1/PS2", Label = "L2 Trigger", CoresHint = "PlayStation 1 & PlayStation 2 (Coming Soon)" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "R2", Category = "PS1/PS2", Label = "R2 Trigger", CoresHint = "PlayStation 1 & PlayStation 2 (Coming Soon)" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "L3", Category = "PS1/PS2", Label = "L3 (Left Stick Click)", CoresHint = "PlayStation 1 DualShock & PlayStation 2 (Coming Soon)" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "R3", Category = "PS1/PS2", Label = "R3 (Right Stick Click)", CoresHint = "PlayStation 1 DualShock & PlayStation 2 (Coming Soon)" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "RStickUp", Category = "PS1/PS2", Label = "Right Analog Up", CoresHint = "PS1 DualShock & PS2 Camera / Aim Up" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "RStickDown", Category = "PS1/PS2", Label = "Right Analog Down", CoresHint = "PS1 DualShock & PS2 Camera / Aim Down" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "RStickLeft", Category = "PS1/PS2", Label = "Right Analog Left", CoresHint = "PS1 DualShock & PS2 Camera / Aim Left" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "RStickRight", Category = "PS1/PS2", Label = "Right Analog Right", CoresHint = "PS1 DualShock & PS2 Camera / Aim Right" });

            for (int n = 1; n <= 9; n++)
                _allKeyRows.Add(new KeyBindingRow { ActionId = $"Num{n}", Category = "J2ME", Label = $"Keypad {n}", CoresHint = "J2ME: Q/W = Softkeys, Enter = OK, Arrows = D-Pad, 0–9 = Keypad" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "Num0", Category = "J2ME", Label = "Keypad 0", CoresHint = "J2ME Phone (0 / Numpad 0 • Esc = In-Game Menu)" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "NumStar", Category = "J2ME", Label = "Keypad * (Star)", CoresHint = "J2ME Phone (* / E key)" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "NumHash", Category = "J2ME", Label = "Keypad # (Hash)", CoresHint = "J2ME Phone (# / R key)" });

            _allKeyRows.Add(new KeyBindingRow { ActionId = "Pause", Category = "Hotkeys", Label = "Pause / Resume", CoresHint = "Emulator Global Shortcut (In-Game)" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "QuickSave", Category = "Hotkeys", Label = "Quick Save (Slot 1)", CoresHint = "Emulator Global Shortcut (In-Game)" });
            _allKeyRows.Add(new KeyBindingRow { ActionId = "QuickLoad", Category = "Hotkeys", Label = "Quick Load (Slot 1)", CoresHint = "Emulator Global Shortcut (In-Game)" });
        }

        private void ApplyKeyBindingsToEngineAndUI()
        {
            _engine.Bindings = _bindings;
            DpadModeBtn.Foreground = SystemCatalog.CreateBrush(_bindings.IsWasdPreset ? "#D1D1D6" : "#FF5449");
            WasdModeBtn.Foreground = SystemCatalog.CreateBrush(_bindings.IsWasdPreset ? "#FF5449" : "#D1D1D6");
            SettingsKeyBindingsBadge.Text = $"{(_bindings.IsWasdPreset ? "WASD" : "D-Pad")} • View & Edit ›";
            PausedHintText.Text = $"Press {KeyBindingsConfig.FormatVirtualKey(_bindings.Pause)} or click Resume";

            foreach (var row in _allKeyRows)
            {
                row.VirtualKey = _bindings.GetByAction(row.ActionId);
                row.IsEditMode = _isEditingKeys;
                row.IsListening = ReferenceEquals(_listeningRow, row);
            }
            ApplyKeyBindingFilter();
        }

        private void ApplyKeyBindingFilter()
        {
            _filteredKeyRows.Clear();
            var query = _activeKbTab.Equals("All", StringComparison.OrdinalIgnoreCase)
                ? _allKeyRows : _allKeyRows.Where(r => r.Category.Equals(_activeKbTab, StringComparison.OrdinalIgnoreCase));
            foreach (var row in query) _filteredKeyRows.Add(row);

            var activeStyle = (Style)FindResource("CategoryPillActiveBtn");
            var normalStyle = (Style)FindResource("CategoryPillBtn");
            foreach (var t in new[] { KbTabAll, KbTabConsole, KbTabPs, KbTabJ2me, KbTabHotkeys })
                t.Style = (t.Tag?.ToString() ?? "").Equals(_activeKbTab, StringComparison.OrdinalIgnoreCase) ? activeStyle : normalStyle;
        }

        private void OpenKeyBindings_Click(object sender, RoutedEventArgs e)
        {
            SettingsOverlay.Visibility = KeyBindingsMoreMenu.Visibility = Visibility.Collapsed;
            SetKeyEditMode(false); ApplyKeyBindingsToEngineAndUI();
            KeyBindingsOverlay.Visibility = Visibility.Visible;
            SyncDockedHosts();
        }

        private void CloseKeyBindings_Click(object sender, RoutedEventArgs e)
        {
            CancelKeyListening(); SetKeyEditMode(false);
            KeyBindingsMoreMenu.Visibility = KeyBindingsOverlay.Visibility = Visibility.Collapsed;
            SettingsOverlay.Visibility = Visibility.Visible;
            SyncDockedHosts();
        }

        private void KeyBindingsOverlay_MouseDown(object sender, MouseButtonEventArgs e) { if (KeyBindingsMoreMenu.Visibility == Visibility.Visible) KeyBindingsMoreMenu.Visibility = Visibility.Collapsed; }
        private void KeyBindingsMoreBtn_Click(object sender, RoutedEventArgs e) => KeyBindingsMoreMenu.Visibility = KeyBindingsMoreMenu.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        private void KeyBindingTab_Click(object sender, RoutedEventArgs e) { if (sender is Button btn && btn.Tag is string tab) { CancelKeyListening(); _activeKbTab = tab; ApplyKeyBindingFilter(); } }
        private void ToggleEditKeys_Click(object sender, RoutedEventArgs e) { KeyBindingsMoreMenu.Visibility = Visibility.Collapsed; SetKeyEditMode(!_isEditingKeys); }
        private void FinishEditKeys_Click(object sender, RoutedEventArgs e) { SetKeyEditMode(false); ShowToast("Key bindings saved"); }

        private void SetKeyEditMode(bool enabled)
        {
            _isEditingKeys = enabled;
            if (!enabled) CancelKeyListening();
            KeyEditModeBanner.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
            ToggleEditKeysMenuBtn.Content = enabled ? "✓  Finish Editing" : "✎  Edit Key Bindings";
            KeyBindingsSubText.Text = enabled ? "Click any key pill below and press a new key to rebind" : "PC controls for all consoles, PS1/PS2 sticks, J2ME keypad & hotkeys";
            foreach (var row in _allKeyRows) row.IsEditMode = enabled;
        }

        private void CancelKeyListening()
        {
            if (_listeningRow != null) { _listeningRow.IsListening = false; _listeningRow = null; }
            KeyEditModeHintText.Text = "Edit Mode ON — Click any key pill below, then press a new key (Esc cancels)";
        }

        private void KeyBindingCap_Click(object sender, RoutedEventArgs e)
        {
            KeyBindingsMoreMenu.Visibility = Visibility.Collapsed;
            if (!_isEditingKeys) { ShowToast("Open ⋮ menu above and select Edit Key Bindings"); return; }
            if (sender is not Button btn || btn.Tag is not KeyBindingRow row) return;
            if (ReferenceEquals(_listeningRow, row)) { CancelKeyListening(); return; }
            CancelKeyListening();
            _listeningRow = row;
            row.IsListening = true;
            KeyEditModeHintText.Text = $"Press any key for \"{row.Label}\" (Press Esc to cancel)";
        }

        private void ResetDpadKeys_Click(object sender, RoutedEventArgs e) { KeyBindingsMoreMenu.Visibility = Visibility.Collapsed; CancelKeyListening(); _bindings = KeyBindingsConfig.CreateDefaultDpad(); ApplyKeyBindingsToEngineAndUI(); SaveLibrary(); ShowToast("Reset to D-Pad default bindings"); }
        private void ResetWasdKeys_Click(object sender, RoutedEventArgs e) { KeyBindingsMoreMenu.Visibility = Visibility.Collapsed; CancelKeyListening(); _bindings = KeyBindingsConfig.CreateDefaultWasd(); ApplyKeyBindingsToEngineAndUI(); SaveLibrary(); ShowToast("Reset to WASD default bindings"); }

        private static int ExtractVirtualKey(KeyEventArgs e)
        {
            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            return key switch
            {
                Key.LeftShift => 0xA0, Key.RightShift => 0xA1, Key.LeftCtrl => 0xA2, Key.RightCtrl => 0xA3, Key.LeftAlt => 0xA4, Key.RightAlt => 0xA5,
                _ => KeyInterop.VirtualKeyFromKey(key)
            };
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (_listeningRow == null) return;
            e.Handled = true;
            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.Escape) { CancelKeyListening(); return; }
            if (key is Key.LWin or Key.RWin or Key.None) return;
            int vk = ExtractVirtualKey(e);
            if (vk <= 0) return;

            _bindings.SetByAction(_listeningRow.ActionId, vk);
            string label = _listeningRow.Label;
            CancelKeyListening();
            ApplyKeyBindingsToEngineAndUI();
            SaveLibrary();
            ShowToast($"{label} → {KeyBindingsConfig.FormatVirtualKey(vk)}");
        }

        // ================= UNIFIED BIOS VALIDATION, AUTO-SORT & SCAN MY PC =================

        private static bool IsCompanionOrMetaInZip(string entryFullName, string entryName)
        {
            if (SystemCatalog.IsIgnoredZipMetadata(entryFullName, entryName)) return true;
            string ext = Path.GetExtension(entryName).ToLowerInvariant();
            return ext is ".key" or ".rtb" or ".pat" or ".readme" or ".doc" or ".docx";
        }

        private void BiosPill_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is BiosPillItem pill)
                ImportBiosForKey(pill.BiosKey);
        }

        private void BiosContextImport_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem mi && mi.Tag is BiosPillItem pill)
                ImportBiosForKey(pill.BiosKey);
        }

        private void BiosContextDelete_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem mi && mi.Tag is BiosPillItem pill)
            {
                _pendingDeleteBios = pill;
                ConfirmDeleteBiosTitle.Text = $"DELETE {pill.ShortName.ToUpperInvariant()} BIOS?";
                ConfirmDeleteBiosBody.Text = $"Delete imported {pill.Title} files? Games for this system may require importing BIOS files again.";
                ConfirmDeleteBiosOverlay.Visibility = Visibility.Visible;
            }
        }

        private void ConfirmDeleteBiosNo_Click(object sender, RoutedEventArgs e)
        {
            _pendingDeleteBios = null;
            ConfirmDeleteBiosOverlay.Visibility = Visibility.Collapsed;
        }

        private void ConfirmDeleteBiosYes_Click(object sender, RoutedEventArgs e)
        {
            ConfirmDeleteBiosOverlay.Visibility = Visibility.Collapsed;
            var pill = _pendingDeleteBios;
            _pendingDeleteBios = null;
            if (pill == null) return;

            try
            {
                switch (pill.BiosKey)
                {
                    case "ps2": DeleteFilesInDir(_ps2BiosDir); break;
                    case "xbox": DeleteFilesInDir(_xemuSystemDir); break;
                    case "symbian": DeleteFilesInDir(_symbianBiosDir); break;
                    case "saturn":
                        TryDeleteFile(Path.Combine(_systemDir, "sega_101.bin"));
                        TryDeleteFile(Path.Combine(_systemDir, "mpr-17933.bin"));
                        break;
                    case "segacd":
                        TryDeleteFile(Path.Combine(_systemDir, "bios_CD_U.bin"));
                        TryDeleteFile(Path.Combine(_systemDir, "bios_CD_E.bin"));
                        TryDeleteFile(Path.Combine(_systemDir, "bios_CD_J.bin"));
                        break;
                    case "fds": TryDeleteFile(Path.Combine(_systemDir, "disksys.rom")); break;
                    case "atari5200": TryDeleteFile(Path.Combine(_systemDir, "5200.rom")); break;
                    case "amiga":
                        foreach (var f in Directory.EnumerateFiles(_systemDir, "kick*.*")) TryDeleteFile(f);
                        break;
                }
                RefreshCoreStatuses();
                if (_selectedRom != null && PrepOverlay.Visibility == Visibility.Visible) RefreshPrepPanelUI(_selectedRom);
                ShowToast($"{pill.ShortName} BIOS files deleted");
            }
            catch { ShowToast($"Could not delete {pill.ShortName} BIOS files", isWarning: true); }
        }

        private static void DeleteFilesInDir(string dir) { if (Directory.Exists(dir)) foreach (var f in Directory.GetFiles(dir)) TryDeleteFile(f); }
        private static void TryDeleteFile(string path) { try { if (File.Exists(path)) File.Delete(path); } catch { } }

        private void ImportBiosForKey(string biosKey)
        {
            var pill = _biosPills.FirstOrDefault(p => p.BiosKey == biosKey);
            var dlg = new OpenFileDialog
            {
                Title = $"Import {pill?.Title ?? "BIOS Files"} (Files or ZIP)",
                Multiselect = true,
                Filter = "BIOS / Firmware Files & ZIP|*.bin;*.rom;*.rom0;*.rom1;*.rom2;*.erom;*.nvm;*.mec;*.qcow2;*.img;*.rpkg;*.vpl;*.fpsx;*.zip|All Files|*.*"
            };
            if (dlg.ShowDialog() != true) return;

            int imported = 0, rejectedDirect = 0, rejectedFromZip = 0;
            var labels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string file in dlg.FileNames)
            {
                try
                {
                    if (Path.GetExtension(file).Equals(".zip", StringComparison.OrdinalIgnoreCase))
                    {
                        using var arc = ZipFile.OpenRead(file);
                        int zipImported = 0, zipRejected = 0;
                        foreach (var entry in arc.Entries)
                        {
                            if (IsCompanionOrMetaInZip(entry.FullName, entry.Name)) continue;
                            string tmp = Path.Combine(Path.GetTempPath(), $"greyemu_bios_{Guid.NewGuid():N}{Path.GetExtension(entry.Name)}");
                            try
                            {
                                entry.ExtractToFile(tmp, true);
                                if (TryInstallBiosForSpecificKey(biosKey, tmp, entry.Name, out string tag))
                                { zipImported++; labels.Add(tag); }
                                else zipRejected++;
                            }
                            finally { TryDeleteFile(tmp); }
                        }

                        imported += zipImported;
                        if (zipImported == 0) rejectedFromZip += Math.Max(1, zipRejected);
                    }
                    else
                    {
                        if (TryInstallBiosForSpecificKey(biosKey, file, Path.GetFileName(file), out string tag))
                        { imported++; labels.Add(tag); }
                        else rejectedDirect++;
                    }
                }
                catch { rejectedDirect++; }
            }

            RefreshCoreStatuses();
            if (_selectedRom != null && PrepOverlay.Visibility == Visibility.Visible) RefreshPrepPanelUI(_selectedRom);

            string shortName = pill?.ShortName ?? biosKey;
            string summary = labels.Count <= 3
                ? string.Join(", ", labels)
                : $"{imported} {shortName} files";

            if (imported > 0 && rejectedDirect == 0)
                ShowToast($"Verified & imported {shortName}: {summary} ✓");
            else if (imported > 0)
                ShowToast($"Imported {summary} • Rejected {rejectedDirect} invalid file{(rejectedDirect == 1 ? "" : "s")}", isWarning: true);
            else
                ShowToast($"Invalid {shortName} file — {pill?.RequirementHint ?? "valid BIOS required"}", isWarning: true);
        }

        private bool TryInstallBiosForSpecificKey(string biosKey, string srcPath, string origName, out string label)
        {
            label = string.Empty;
            Directory.CreateDirectory(_systemDir);
            switch (biosKey)
            {
                case "ps2":
                    Directory.CreateDirectory(_ps2BiosDir);
                    if (SystemCatalog.IsValidPs2MainBios(srcPath)) { File.Copy(srcPath, Path.Combine(_ps2BiosDir, origName), true); label = "PS2 BIOS"; return true; }
                    if (SystemCatalog.IsValidPs2Companion(srcPath)) { File.Copy(srcPath, Path.Combine(_ps2BiosDir, origName), true); label = "PS2 Companion"; return true; }
                    return false;

                case "xbox":
                    Directory.CreateDirectory(_xemuSystemDir);
                    var kind = SystemCatalog.ClassifyXboxFile(srcPath);
                    if (kind == XboxSystemFileKind.Invalid) return false;
                    File.Copy(srcPath, Path.Combine(_xemuSystemDir, origName), true);
                    label = kind switch { XboxSystemFileKind.Mcpx => "MCPX", XboxSystemFileKind.FlashBios => "Flash BIOS", _ => "HDD" };
                    return true;

                case "saturn":
                    if (!SystemCatalog.IsValidSaturnBios(srcPath)) return false;
                    string satTarget = (origName.Contains("101", StringComparison.OrdinalIgnoreCase) || origName.Contains("jp", StringComparison.OrdinalIgnoreCase)) ? "sega_101.bin" : "mpr-17933.bin";
                    File.Copy(srcPath, Path.Combine(_systemDir, satTarget), true);
                    label = satTarget;
                    return true;

                case "segacd":
                    if (!SystemCatalog.IsValidSegaCdBios(srcPath)) return false;
                    string cdTarget = origName.Contains("_e", StringComparison.OrdinalIgnoreCase) || origName.Contains("eu", StringComparison.OrdinalIgnoreCase) ? "bios_CD_E.bin"
                                    : origName.Contains("_j", StringComparison.OrdinalIgnoreCase) || origName.Contains("jp", StringComparison.OrdinalIgnoreCase) ? "bios_CD_J.bin"
                                    : "bios_CD_U.bin";
                    File.Copy(srcPath, Path.Combine(_systemDir, cdTarget), true);
                    label = cdTarget;
                    return true;

                case "fds":
                    if (!SystemCatalog.IsValidFdsBios(srcPath)) return false;
                    File.Copy(srcPath, Path.Combine(_systemDir, "disksys.rom"), true);
                    label = "disksys.rom";
                    return true;

                case "atari5200":
                    if (!SystemCatalog.IsValidAtari5200Bios(srcPath)) return false;
                    File.Copy(srcPath, Path.Combine(_systemDir, "5200.rom"), true);
                    label = "5200.rom";
                    return true;

                case "amiga":
                    if (!SystemCatalog.IsValidAmigaKickstart(srcPath)) return false;
                    long len = new FileInfo(srcPath).Length;
                    string kickTarget = origName.StartsWith("kick", StringComparison.OrdinalIgnoreCase)
                        ? origName : (len == 524288 ? "kick40068.A1200" : "kick34005.A500");
                    File.Copy(srcPath, Path.Combine(_systemDir, kickTarget), true);
                    label = kickTarget;
                    return true;

                case "symbian":
                    if (!SystemCatalog.IsValidSymbianFirmware(srcPath)) return false;
                    Directory.CreateDirectory(_symbianBiosDir);
                    File.Copy(srcPath, Path.Combine(_symbianBiosDir, origName), true);
                    label = origName;
                    return true;
            }
            return false;
        }

        private bool TryAutoSortBiosFile(string srcPath, string origName, HashSet<string> importedTags)
        {
            if (TryInstallBiosForSpecificKey("ps2", srcPath, origName, out _)) { importedTags.Add("PS2"); return true; }
            if (TryInstallBiosForSpecificKey("saturn", srcPath, origName, out _)) { importedTags.Add("Saturn"); return true; }
            if (TryInstallBiosForSpecificKey("segacd", srcPath, origName, out _)) { importedTags.Add("Sega CD"); return true; }
            if (TryInstallBiosForSpecificKey("fds", srcPath, origName, out _)) { importedTags.Add("FDS"); return true; }
            if (TryInstallBiosForSpecificKey("atari5200", srcPath, origName, out _)) { importedTags.Add("Atari 5200"); return true; }
            if (TryInstallBiosForSpecificKey("amiga", srcPath, origName, out _)) { importedTags.Add("Amiga"); return true; }
            if (TryInstallBiosForSpecificKey("symbian", srcPath, origName, out _)) { importedTags.Add("Symbian"); return true; }
            if (TryInstallBiosForSpecificKey("xbox", srcPath, origName, out _)) { importedTags.Add("Xbox"); return true; }
            return false;
        }

        private void ImportBiosPack_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Auto-Sort BIOS Pack (.zip or Multiple BIOS Files)",
                Multiselect = true,
                Filter = "BIOS Files & Packs|*.zip;*.bin;*.rom;*.rom0;*.rom1;*.rom2;*.erom;*.nvm;*.mec;*.qcow2;*.img;*.rpkg;*.vpl;*.fpsx|All Files|*.*"
            };
            if (dlg.ShowDialog() != true) return;

            var importedTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int ok = 0;

            foreach (string file in dlg.FileNames)
            {
                try
                {
                    if (Path.GetExtension(file).Equals(".zip", StringComparison.OrdinalIgnoreCase))
                    {
                        using var arc = ZipFile.OpenRead(file);
                        foreach (var entry in arc.Entries)
                        {
                            if (IsCompanionOrMetaInZip(entry.FullName, entry.Name)) continue;
                            string tmp = Path.Combine(Path.GetTempPath(), $"greyemu_pack_{Guid.NewGuid():N}{Path.GetExtension(entry.Name)}");
                            try
                            {
                                entry.ExtractToFile(tmp, true);
                                if (TryAutoSortBiosFile(tmp, entry.Name, importedTags)) ok++;
                            }
                            finally { TryDeleteFile(tmp); }
                        }
                    }
                    else
                    {
                        if (TryAutoSortBiosFile(file, Path.GetFileName(file), importedTags)) ok++;
                    }
                }
                catch { }
            }

            RefreshCoreStatuses();
            if (ok > 0)
                ShowToast($"Auto-sorted {ok} valid BIOS file{(ok == 1 ? "" : "s")}: {string.Join(", ", importedTags)} ✓");
            else
                ShowToast("No valid BIOS files found in selection", isWarning: true);
        }

        private void ScanPcBios_Click(object sender, RoutedEventArgs e)
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

            string[] searchDirs =
            {
                Path.Combine(appData, "RetroArch", "system"),
                @"C:\RetroArch-Win64\system",
                Path.Combine(docs, "PCSX2", "bios"),
                Path.Combine(appData, "PCSX2", "bios"),
                Path.Combine(appData, "xemu", "xemu"),
                Path.Combine(localApp, "xemu")
            };

            var foundTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int count = 0;

            foreach (string dir in searchDirs)
            {
                if (!Directory.Exists(dir)) continue;
                try
                {
                    foreach (string f in Directory.EnumerateFiles(dir, "*.*", SearchOption.TopDirectoryOnly))
                        if (TryAutoSortBiosFile(f, Path.GetFileName(f), foundTags)) count++;
                }
                catch { }
            }

            RefreshCoreStatuses();
            if (count > 0) ShowToast($"Scanned PC & imported {count} BIOS file{(count == 1 ? "" : "s")}: {string.Join(", ", foundTags)} ✓");
            else ShowToast("No existing BIOS files found in RetroArch / PCSX2 / xemu folders", isWarning: true);
        }

        private void PrepImportBios_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRom == null) return;
            string key = GetRequiredBiosKey(_selectedRom.Platform) ?? (_selectedRom.Platform == "Symbian" ? "symbian" : "xbox");
            ImportBiosForKey(key);
        }

        // ================= CORE MANAGER STATUS, FILTER & LIVE-PROGRESS INSTALL =================

        private bool IsCoreInstalled(string coreId)
        {
            if (coreId.Equals("freej2me_plus_libretro.dll", StringComparison.OrdinalIgnoreCase))
                return J2meHost.FindStandaloneJar(_systemDir) != null && J2meHost.FindJavaBinDir(_runtimeJreDir) != null;
            if (IsStandaloneCore(coreId))
                return StandaloneHost.IsInstalled(_runtimeRootDir, coreId);
            return File.Exists(Path.Combine(_coresDir, coreId));
        }

        private bool IsCategoryCoreInstalled(string category)
        {
            if (category is "All" or "Favorites") return true;
            return _allCoreItems.Any(c => c.IsInstalled && c.Categories.Contains(category, StringComparer.OrdinalIgnoreCase));
        }

        private void UpdateInstallAllButtonState()
        {
            if (InstallAllCoresBtn == null) return;

            if (_isDownloadingCore)
            {
                InstallAllCoresBtn.IsEnabled = true;
                InstallAllCoresBtn.Content = $"✕  Cancel ({_batchDone} / {_batchTotal})";
                return;
            }

            int busyCount = _allCoreItems.Count(c => c.IsBusy);
            int missingIdle = _allCoreItems.Count(c => !c.IsInstalled && !c.IsBusy);

            if (missingIdle > 0)
            {
                InstallAllCoresBtn.IsEnabled = true;
                InstallAllCoresBtn.Content = $"⬇  Install {missingIdle} Missing Core{(missingIdle == 1 ? "" : "s")}";
            }
            else if (busyCount > 0)
            {
                InstallAllCoresBtn.IsEnabled = false;
                InstallAllCoresBtn.Content = busyCount == 1
                    ? "⏳  Downloading 1 Core..."
                    : $"⏳  Downloading {busyCount} Cores...";
            }
            else
            {
                InstallAllCoresBtn.IsEnabled = false;
                InstallAllCoresBtn.Content = "✓  All Cores Installed";
            }
        }

        private void RefreshCoreStatuses(bool forceFilterRebuild = false)
        {
            int installed = 0;
            foreach (var item in _allCoreItems)
            {
                bool exists = IsCoreInstalled(item.CoreId);
                item.IsInstalled = exists;
                if (exists && !item.IsBusy) item.CustomStatus = null;
                if (exists) installed++;
            }

            foreach (var pill in _biosPills)
            {
                pill.IsReady = SystemCatalog.IsBiosReady(pill.BiosKey, _systemDir);
                pill.StatusDetail = pill.BiosKey == "xbox"
                    ? SystemCatalog.GetXboxMissingSummary(_xemuSystemDir)
                    : (pill.IsReady ? "Ready ✓" : pill.RequirementHint);
            }

            if (CoreManagerCountText != null)
            {
                CoreManagerCountText.Text = $"{installed} / {_allCoreItems.Count} Installed";
                CoreManagerCountText.Foreground = SystemCatalog.CreateBrush(installed == _allCoreItems.Count ? "#30D158" : "#64D2FF");
            }
            if (SettingsCoresBadge != null)
            {
                SettingsCoresBadge.Text = $"{installed} / {_allCoreItems.Count} Installed";
                SettingsCoresBadge.Foreground = SystemCatalog.CreateBrush(installed == _allCoreItems.Count ? "#30D158" : "#64D2FF");
            }

            UpdateInstallAllButtonState();

            if (forceFilterRebuild || _filteredCoreItems.Count == 0 || _coreFilterTab != "All")
                ApplyCoreManagerFilter();

            RefreshDynamicDrawer(installed);
        }

        private void ApplyCoreManagerFilter()
        {
            _filteredCoreItems.Clear();
            IEnumerable<CoreCatalogItem> query = _allCoreItems;

            if (_coreFilterTab == "Installed") query = query.Where(c => c.IsInstalled);
            else if (_coreFilterTab == "Missing") query = query.Where(c => !c.IsInstalled);

            if (!string.IsNullOrEmpty(_coreSearchQuery))
                query = query.Where(c =>
                    c.DisplayName.Contains(_coreSearchQuery, StringComparison.OrdinalIgnoreCase) ||
                    c.EngineLabel.Contains(_coreSearchQuery, StringComparison.OrdinalIgnoreCase) ||
                    c.PlatformsLabel.Contains(_coreSearchQuery, StringComparison.OrdinalIgnoreCase));

            foreach (var item in query) _filteredCoreItems.Add(item);

            var activeStyle = (Style)FindResource("CategoryPillActiveBtn");
            var normalStyle = (Style)FindResource("CategoryPillBtn");
            foreach (var b in new[] { CoreFilterAllBtn, CoreFilterInstalledBtn, CoreFilterMissingBtn })
                if (b != null) b.Style = (b.Tag?.ToString() ?? "") == _coreFilterTab ? activeStyle : normalStyle;
        }

        private void CoreFilterTab_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string tab) { _coreFilterTab = tab; ApplyCoreManagerFilter(); }
        }

        private void CoreSearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _coreSearchQuery = CoreSearchBox.Text.Trim();
            bool hasText = !string.IsNullOrEmpty(_coreSearchQuery);
            CoreSearchPlaceholderText.Visibility = hasText ? Visibility.Collapsed : Visibility.Visible;
            ClearCoreSearchBtn.Visibility = hasText ? Visibility.Visible : Visibility.Collapsed;
            ApplyCoreManagerFilter();
        }

        private void ClearCoreSearch_Click(object sender, RoutedEventArgs e) { CoreSearchBox.Text = string.Empty; CoreSearchBox.Focus(); }

        private void RefreshDynamicDrawer(int installedCoreCount)
        {
            bool anyCore = installedCoreCount > 0;
            NoCoresPromptBtn.Visibility = anyCore ? Visibility.Collapsed : Visibility.Visible;
            EmptyStateHintText.Text = anyCore ? "Click + or drag & drop ROMs / ZIPs anywhere" : "Download a core from Core Manager above, then add your ROMs";

            _visibleDrawerCategories.Clear();
            foreach (var cat in _allDrawerCategories)
            {
                if (IsCategoryCoreInstalled(cat.Tag))
                    _visibleDrawerCategories.Add(cat);
            }

            if (!_activeCategory.Equals("All", StringComparison.OrdinalIgnoreCase) && !IsCategoryCoreInstalled(_activeCategory))
            { _activeCategory = "All"; UpdateCategoryPillStyles(); ApplyLibraryFilter(); }
            else UpdateCategoryPillStyles();
        }

        private void OpenCoreManager_Click(object sender, RoutedEventArgs e)
        {
            RightCoresFloatingPanel.Visibility = Visibility.Collapsed;
            RightCoresPeekTab.Visibility = Visibility.Visible;
            AddDropdownMenu.Visibility = SettingsOverlay.Visibility = ResetAppOverlay.Visibility = ReleaseNotesOverlay.Visibility = SaveSlotOverlay.Visibility = PrepOverlay.Visibility = KeyBindingsOverlay.Visibility = Visibility.Collapsed;
            if (_engine.IsRunning) _engine.IsPaused = true;
            RefreshCoreStatuses(forceFilterRebuild: true);
            CoreManagerOverlay.Visibility = Visibility.Visible;
            SyncDockedHosts();
        }

        private void CloseCoreManager_Click(object sender, RoutedEventArgs e)
        {
            ConfirmDeleteBiosOverlay.Visibility = CoreManagerOverlay.Visibility = Visibility.Collapsed;
            if (_engine.IsRunning) { _engine.IsPaused = _isManuallyPaused; PausedOverlay.Visibility = _isManuallyPaused ? Visibility.Visible : Visibility.Collapsed; }
            SyncDockedHosts();
        }

        private void OpenBiosFolder_Click(object sender, RoutedEventArgs e) { try { Directory.CreateDirectory(_systemDir); Process.Start(new ProcessStartInfo("explorer.exe", _systemDir) { UseShellExecute = true }); } catch { } }
        private async void DownloadSingleCore_Click(object sender, RoutedEventArgs e) { if (sender is Button btn && btn.Tag is CoreCatalogItem item) await DownloadAndInstallCoreAsync(item); }

        private void DeleteSingleCore_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not CoreCatalogItem item || item.IsBusy) return;
            if (IsAnyGameRunning && _activeRom != null && _activeRom.CoreDllName.Equals(item.CoreId, StringComparison.OrdinalIgnoreCase))
            { ShowToast("Stop the running game before deleting this core", isWarning: true); return; }

            try
            {
                if (item.Kind == CoreEngineKind.Standalone)
                    StandaloneHost.DeleteEngine(_runtimeRootDir, item.CoreId);
                else if (item.Kind == CoreEngineKind.J2me)
                {
                    foreach (var jar in new[] { "freej2me_plus.jar", "freej2me.jar", "freej2me_plus-lr.jar", "freej2me-lr.jar" })
                        TryDeleteFile(Path.Combine(_systemDir, jar));
                }
                else TryDeleteFile(Path.Combine(_coresDir, item.CoreId));

                item.IsInstalled = false; item.CustomStatus = null;
                RefreshCoreStatuses(forceFilterRebuild: _coreFilterTab != "All");
                UpdateLibraryVisibility();
                ShowToast($"{item.DisplayName} deleted");
            }
            catch { ShowToast($"Could not delete {item.DisplayName} (file in use)", isWarning: true); }
        }

        private async void InstallAllCores_Click(object sender, RoutedEventArgs e)
        {
            if (_isDownloadingCore)
            {
                _batchCts?.Cancel();
                ShowToast("Stopping remaining core downloads...", isWarning: true);
                return;
            }

            var missing = _allCoreItems
                .Where(c => !IsCoreInstalled(c.CoreId) && !c.IsBusy )
                .OrderBy(c => c.Kind == CoreEngineKind.Libretro ? 0 : (c.Kind == CoreEngineKind.J2me ? 1 : 2))
                .ToList();

            if (missing.Count == 0)
            {
                UpdateInstallAllButtonState();
                return;
            }

            _isDownloadingCore = true;
            _batchDone = 0;
            _batchTotal = missing.Count;
            _batchCts?.Dispose();
            _batchCts = new CancellationTokenSource();
            var ct = _batchCts.Token;

            foreach (var item in missing) item.CustomStatus = "Queued...";
            UpdateInstallAllButtonState();
            ShowToast($"Starting download of {_batchTotal} missing core{(_batchTotal == 1 ? "" : "s")}...");

            int ok = 0;
            using var gate = new SemaphoreSlim(3);
            try
            {
                var tasks = missing.Select(async item =>
                {
                    await gate.WaitAsync();
                    try
                    {
                        if (ct.IsCancellationRequested)
                        {
                            if (!item.IsInstalled) item.CustomStatus = null;
                            return;
                        }

                        if (await DownloadAndInstallCoreAsync(item))
                            Interlocked.Increment(ref ok);
                    }
                    finally
                    {
                        Interlocked.Increment(ref _batchDone);
                        UpdateInstallAllButtonState();
                        gate.Release();
                    }
                }).ToList();

                await Task.WhenAll(tasks);
            }
            finally
            {
                bool cancelled = ct.IsCancellationRequested;
                foreach (var item in missing)
                    if (!item.IsInstalled && item.CustomStatus == "Queued...") item.CustomStatus = null;

                _isDownloadingCore = false;
                _batchCts?.Dispose();
                _batchCts = null;
                RefreshCoreStatuses(forceFilterRebuild: _coreFilterTab != "All");
                ShowToast(
                    cancelled ? $"Stopped • Installed {ok} / {_batchTotal} cores" : $"Installed {ok} / {_batchTotal} cores",
                    isWarning: ok < _batchTotal);
            }
        }

        private static ZipArchiveEntry? PickBestWindowsX64Dll(ZipArchive archive)
        {
            var dlls = archive.Entries.Where(e => e.Name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)).ToList();
            if (dlls.Count <= 1) return dlls.FirstOrDefault();
            return dlls.FirstOrDefault(e => e.FullName.Contains("x86_64", StringComparison.OrdinalIgnoreCase) || e.FullName.Contains("win64", StringComparison.OrdinalIgnoreCase) || e.FullName.Contains("x64", StringComparison.OrdinalIgnoreCase))
                ?? dlls.FirstOrDefault(e => !e.FullName.Contains("x86", StringComparison.OrdinalIgnoreCase) && !e.FullName.Contains("win32", StringComparison.OrdinalIgnoreCase))
                ?? dlls[0];
        }

        private async Task<bool> DownloadAndInstallCoreAsync(CoreCatalogItem item)
        {
            if (item.IsBusy) return false;
            if (item.Kind == CoreEngineKind.J2me) return await DownloadJ2meBundleAsync(item);
            if (item.Kind == CoreEngineKind.Standalone) return await DownloadStandaloneEngineAsync(item);

            item.IsBusy = true;
            item.SetProgress(null);
            item.CustomStatus = "Connecting...";
            UpdateInstallAllButtonState();

            string tempZip = Path.Combine(Path.GetTempPath(), $"greyemu_{Guid.NewGuid():N}.zip");
            try
            {
                bool downloaded = await StandaloneHost.DownloadFileWithProgressAsync(
                    _coreHttp,
                    $"{BuildbotBaseUrl}{item.CoreId}.zip",
                    tempZip,
                    s => Dispatcher.Invoke(() => item.CustomStatus = s),
                    p => Dispatcher.Invoke(() => item.SetProgress(p)),
                    "Downloading");

                if (!downloaded) { item.CustomStatus = "Download Failed"; return false; }

                item.SetProgress(null);
                item.CustomStatus = "Extracting...";
                await Task.Run(() =>
                {
                    Directory.CreateDirectory(_coresDir);
                    using var archive = ZipFile.OpenRead(tempZip);
                    var dll = PickBestWindowsX64Dll(archive) ?? throw new InvalidOperationException("No DLL found.");
                    dll.ExtractToFile(Path.Combine(_coresDir, item.CoreId), overwrite: true);
                });
                item.CustomStatus = null; item.IsInstalled = true;
                if (!_isDownloadingCore) ShowToast($"{item.DisplayName} installed ✓");
                return true;
            }
            catch { item.CustomStatus = "Download Failed"; return false; }
            finally { item.IsBusy = false; TryDeleteFile(tempZip); RefreshCoreStatuses(); }
        }

        private async Task<bool> DownloadStandaloneEngineAsync(CoreCatalogItem item)
        {
            item.IsBusy = true;
            item.SetProgress(null);
            item.CustomStatus = $"Fetching {item.EngineLabel}...";
            UpdateInstallAllButtonState();

            try
            {
                var (ok, status) = await StandaloneHost.DownloadEngineAsync(
                    _coreHttp, _runtimeRootDir, item.CoreId,
                    s => Dispatcher.Invoke(() => item.CustomStatus = s),
                    p => Dispatcher.Invoke(() => item.SetProgress(p)));

                item.CustomStatus = ok ? null : status;
                item.IsInstalled = IsCoreInstalled(item.CoreId);
                if (ok && !_isDownloadingCore) ShowToast($"{item.DisplayName} ready ✓");
                return ok;
            }
            catch { item.CustomStatus = "Download Failed"; return false; }
            finally { item.IsBusy = false; RefreshCoreStatuses(); }
        }

        private async Task<bool> DownloadJ2meBundleAsync(CoreCatalogItem item)
        {
            item.IsBusy = true;
            item.SetProgress(null);
            item.CustomStatus = "Fetching J2ME...";
            UpdateInstallAllButtonState();

            string tempJarZip = Path.Combine(Path.GetTempPath(), $"greyemu_j2me_jar_{Guid.NewGuid():N}.zip");
            string tempJreZip = Path.Combine(Path.GetTempPath(), $"greyemu_jre_{Guid.NewGuid():N}.zip");

            try
            {
                using var doc = JsonDocument.Parse(await _coreHttp.GetStringAsync(FreeJ2meReleasesApi));
                string? jarAssetUrl = null;
                bool jarAssetIsZip = true;

                foreach (var rel in doc.RootElement.EnumerateArray())
                {
                    if (!rel.TryGetProperty("assets", out var assets)) continue;
                    foreach (var asset in assets.EnumerateArray())
                    {
                        string name = asset.GetProperty("name").GetString() ?? "";
                        string dl = asset.GetProperty("browser_download_url").GetString() ?? "";
                        if (name.EndsWith(".jar", StringComparison.OrdinalIgnoreCase) && !name.EndsWith("-lr.jar", StringComparison.OrdinalIgnoreCase) && !name.EndsWith("-sdl.jar", StringComparison.OrdinalIgnoreCase))
                        { jarAssetUrl = dl; jarAssetIsZip = false; break; }
                        if (jarAssetUrl == null && name.Contains("freej2me", StringComparison.OrdinalIgnoreCase) && !name.Contains("libretro", StringComparison.OrdinalIgnoreCase) && name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                        { jarAssetUrl = dl; jarAssetIsZip = true; }
                    }
                    if (jarAssetUrl != null) break;
                }

                if (string.IsNullOrEmpty(jarAssetUrl)) { item.CustomStatus = "Release Not Found"; return false; }

                string targetJarPath = Path.Combine(_systemDir, "freej2me_plus.jar");
                string downloadDest = jarAssetIsZip ? tempJarZip : targetJarPath;
                bool engineOk = await StandaloneHost.DownloadFileWithProgressAsync(
                    _coreHttp, jarAssetUrl, downloadDest,
                    s => Dispatcher.Invoke(() => item.CustomStatus = s),
                    p => Dispatcher.Invoke(() => item.SetProgress(p)),
                    "Engine");
                if (!engineOk) { item.CustomStatus = "Download Failed"; return false; }

                if (jarAssetIsZip)
                {
                    item.SetProgress(null);
                    item.CustomStatus = "Extracting Engine...";
                    await Task.Run(() =>
                    {
                        using var archive = ZipFile.OpenRead(tempJarZip);
                        var standalone = archive.Entries.FirstOrDefault(e => e.Name.EndsWith(".jar", StringComparison.OrdinalIgnoreCase) && !e.Name.EndsWith("-lr.jar", StringComparison.OrdinalIgnoreCase) && !e.Name.EndsWith("-sdl.jar", StringComparison.OrdinalIgnoreCase))
                            ?? throw new InvalidOperationException("Standalone JAR not found.");
                        standalone.ExtractToFile(targetJarPath, overwrite: true);
                    });
                }

                if (J2meHost.FindJavaBinDir(_runtimeJreDir) == null)
                {
                    bool jreOk = await StandaloneHost.DownloadFileWithProgressAsync(
                        _coreHttp, AdoptiumJre17Url, tempJreZip,
                        s => Dispatcher.Invoke(() => item.CustomStatus = s),
                        p => Dispatcher.Invoke(() => item.SetProgress(p)),
                        "Java");
                    if (!jreOk) { item.CustomStatus = "Java Failed"; return false; }

                    item.SetProgress(null);
                    item.CustomStatus = "Extracting Java...";
                    await Task.Run(() =>
                    {
                        if (Directory.Exists(_runtimeJreDir)) Directory.Delete(_runtimeJreDir, true);
                        Directory.CreateDirectory(_runtimeJreDir);
                        ZipFile.ExtractToDirectory(tempJreZip, _runtimeJreDir, overwriteFiles: true);
                    });
                }

                item.CustomStatus = null;
                item.IsInstalled = IsCoreInstalled(item.CoreId);
                if (!_isDownloadingCore) ShowToast("FreeJ2ME-Plus Engine ready ✓");
                return item.IsInstalled;
            }
            catch { item.CustomStatus = "Download Failed"; return false; }
            finally { item.IsBusy = false; TryDeleteFile(tempJarZip); TryDeleteFile(tempJreZip); RefreshCoreStatuses(); }
        }

        // ================= DRAG & DROP / POINTER / CATEGORY FILTER =================

        private void Window_DragOver(object sender, DragEventArgs e) { e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; }

        private void Window_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetData(DataFormats.FileDrop) is not string[] droppedPaths) return;
            var collected = new List<string>();
            foreach (string path in droppedPaths)
            {
                if (Directory.Exists(path))
                    collected.AddRange(Directory.EnumerateFiles(path, "*.*", SearchOption.AllDirectories)
                        .Where(f => SystemCatalog.SupportedRomExtensions.Contains(Path.GetExtension(f)) || Path.GetExtension(f).Equals(".zip", StringComparison.OrdinalIgnoreCase)));
                else if (File.Exists(path)) collected.Add(path);
            }
            if (collected.Count > 0) ImportPaths(collected);
        }

        private void UpdateGamePointer(MouseEventArgs e, bool pressed)
        {
            if (!_engine.IsRunning || _engine.IsPaused || GameScreen.ActualWidth <= 0 || GameScreen.ActualHeight <= 0) { _engine.SetPointerState(false, 0, 0); return; }
            Point pos = e.GetPosition(GameScreen);
            short px = (short)Math.Round(Math.Clamp((pos.X / GameScreen.ActualWidth) * 2.0 - 1.0, -1.0, 1.0) * 32767.0);
            short py = (short)Math.Round(Math.Clamp((pos.Y / GameScreen.ActualHeight) * 2.0 - 1.0, -1.0, 1.0) * 32767.0);
            _engine.SetPointerState(pressed, px, py);
        }

        private void GameScreen_MouseDown(object sender, MouseButtonEventArgs e) { GameScreen.CaptureMouse(); UpdateGamePointer(e, true); }
        private void GameScreen_MouseMove(object sender, MouseEventArgs e) { if (e.LeftButton == MouseButtonState.Pressed) UpdateGamePointer(e, true); }
        private void GameScreen_MouseUp(object sender, MouseButtonEventArgs e) { UpdateGamePointer(e, false); if (GameScreen.IsMouseCaptured) GameScreen.ReleaseMouseCapture(); }
        private void GameScreen_MouseLeave(object sender, MouseEventArgs e) { if (!GameScreen.IsMouseCaptured) _engine.SetPointerState(false, 0, 0); }

        private void CategoryTab_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string cat)
            {
                _activeCategory = cat;
                UpdateCategoryPillStyles();
                ApplyLibraryFilter();
            }
        }

        private void UpdateCategoryPillStyles()
        {
            foreach (var cat in _allDrawerCategories)
                cat.IsActive = cat.Tag.Equals(_activeCategory, StringComparison.OrdinalIgnoreCase);

            bool isFiltered = !_activeCategory.Equals("All", StringComparison.OrdinalIgnoreCase);
            ActiveFilterChip.Visibility = isFiltered ? Visibility.Visible : Visibility.Collapsed;
            ActiveFilterChipText.Text = _activeCategory == "Favorites" ? "★ Favorites" : _activeCategory;
        }

        private void LibrarySearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _searchQuery = LibrarySearchBox.Text.Trim();
            bool hasText = !string.IsNullOrEmpty(_searchQuery);
            SearchPlaceholderText.Visibility = hasText ? Visibility.Collapsed : Visibility.Visible;
            ClearSearchBtn.Visibility = hasText ? Visibility.Visible : Visibility.Collapsed;
            ApplyLibraryFilter();
        }

        private void ClearSearch_Click(object sender, RoutedEventArgs e) { LibrarySearchBox.Text = string.Empty; LibrarySearchBox.Focus(); }

        private static bool MatchesCategory(RomEntry rom, string category)
        {
            if (category.Equals("All", StringComparison.OrdinalIgnoreCase)) return true;
            if (category.Equals("Favorites", StringComparison.OrdinalIgnoreCase)) return rom.IsFavorite;
            if (category.Equals("Sega", StringComparison.OrdinalIgnoreCase)) return rom.Platform is "Genesis" or "SMS" or "GG" or "SG-1000" or "Sega CD" or "32X" or "Sega";
            if (category.Equals("Atari", StringComparison.OrdinalIgnoreCase)) return rom.Platform is "A2600" or "A5200" or "A7800" or "Lynx" or "Jaguar" or "Atari";
            if (category.Equals("NGP", StringComparison.OrdinalIgnoreCase)) return rom.Platform is "NGP" or "NGC";
            if (category.Equals("WS", StringComparison.OrdinalIgnoreCase)) return rom.Platform is "WS" or "WSC";
            return rom.Platform.Equals(category, StringComparison.OrdinalIgnoreCase);
        }

        private void ApplyLibraryFilter()
        {
            _filteredRoms.Clear();
            IEnumerable<RomEntry> query = _allRoms.Where(r => MatchesCategory(r, _activeCategory));
            if (!string.IsNullOrEmpty(_searchQuery))
                query = query.Where(r => r.DisplayName.Contains(_searchQuery, StringComparison.OrdinalIgnoreCase) || r.CoreName.Contains(_searchQuery, StringComparison.OrdinalIgnoreCase) || r.Platform.Contains(_searchQuery, StringComparison.OrdinalIgnoreCase));

            foreach (var item in query.OrderByDescending(r => r.LastPlayedUtc).ThenBy(r => r.DisplayName, StringComparer.OrdinalIgnoreCase))
                _filteredRoms.Add(item);

            if (_filteredRoms.Count > 0 && (_selectedRom == null || !_filteredRoms.Contains(_selectedRom))) SelectRom(_filteredRoms[0]);
            UpdateLibraryVisibility();
        }

        // ================= LIBRARY PERSISTENCE =================

        private void LoadSavedLibrary()
        {
            if (!File.Exists(_libraryFile)) return;
            try
            {
                var data = JsonSerializer.Deserialize<SavedLibraryData>(File.ReadAllText(_libraryFile));
                if (data == null) return;
                _autoSaveEnabled = data.AutoSaveEnabled;
                _smoothScaling = data.SmoothScaling;
                _stretchAspect = data.StretchAspect;
                _hasSeenReleaseGuide = data.HasSeenReleaseGuide;
                if (data.KeyBindings != null && data.KeyBindings.Up > 0 && data.KeyBindings.A > 0) _bindings = data.KeyBindings;
                if (data.Roms == null || data.Roms.Count == 0) return;

                foreach (var item in data.Roms)
                {
                    if (string.IsNullOrWhiteSpace(item.FilePath) || !File.Exists(item.FilePath)) continue;
                    if (_allRoms.Any(r => r.FilePath.Equals(item.FilePath, StringComparison.OrdinalIgnoreCase))) continue;

                    var fb = ResolvePlatformPreset(Path.GetExtension(item.FilePath).ToLowerInvariant(), item.FilePath);
                    string platform = string.IsNullOrWhiteSpace(item.Platform) ? fb.Platform : item.Platform;
                    var rom = new RomEntry
                    {
                        FilePath = item.FilePath,
                        DisplayName = string.IsNullOrWhiteSpace(item.DisplayName) ? Path.GetFileNameWithoutExtension(item.FilePath) : item.DisplayName,
                        Platform = platform,
                        CoreName = (platform.Equals("PS2", StringComparison.OrdinalIgnoreCase) && (string.IsNullOrWhiteSpace(item.CoreDllName) || item.CoreDllName.Equals("pcsx2_libretro.dll", StringComparison.OrdinalIgnoreCase))) ? "PCSX2" : (string.IsNullOrWhiteSpace(item.CoreName) ? fb.CoreName : item.CoreName),
                        CoreDllName = (platform.Equals("PS2", StringComparison.OrdinalIgnoreCase) && (string.IsNullOrWhiteSpace(item.CoreDllName) || item.CoreDllName.Equals("pcsx2_libretro.dll", StringComparison.OrdinalIgnoreCase))) ? "pcsx2_standalone" : (string.IsNullOrWhiteSpace(item.CoreDllName) ? fb.CoreId : item.CoreDllName),
                        AccentBrush = SystemCatalog.CreateBrush(string.IsNullOrWhiteSpace(item.AccentHex) ? fb.AccentHex : item.AccentHex),
                        IsFavorite = item.IsFavorite,
                        LastPlayedUtc = item.LastPlayedUtc,
                        J2meResolution = string.IsNullOrWhiteSpace(item.J2meResolution) ? "240x320" : item.J2meResolution,
                        J2meResAutoDetected = item.J2meResAutoDetected,
                        J2mePhoneLayout = string.IsNullOrWhiteSpace(item.J2mePhoneLayout) ? "Standard" : item.J2mePhoneLayout,
                        J2meFps = string.IsNullOrWhiteSpace(item.J2meFps) ? "Auto" : item.J2meFps,
                        J2mePointerMode = string.IsNullOrWhiteSpace(item.J2mePointerMode) ? "Touch" : item.J2mePointerMode,
                        J2meRotate = item.J2meRotate,
                        J2meSound = item.J2meSound,
                        GpuRenderer = !string.IsNullOrWhiteSpace(item.GpuRenderer) ? item.GpuRenderer : (!string.IsNullOrWhiteSpace(item.XboxGpuRenderer) ? item.XboxGpuRenderer : "Auto")
                    };

                    if (platform == "J2ME" && string.IsNullOrWhiteSpace(item.J2meResolution))
                    {
                        var meta = J2meHost.InspectJar(rom.FilePath);
                        rom.J2meResolution = meta.Resolution;
                        rom.J2meResAutoDetected = meta.AutoDetected;
                        rom.J2mePhoneLayout = meta.PhoneLayout;
                        TryExtractJ2meIcon(rom, meta.IconEntryPath);
                    }

                    _allRoms.Add(rom);
                    _ = LoadOrFetchCoverArtAsync(rom);
                }

                ApplyLibraryFilter();
                if (_allRoms.Count > 0)
                {
                    var match = !string.IsNullOrWhiteSpace(data.SelectedFilePath) ? _allRoms.FirstOrDefault(r => r.FilePath.Equals(data.SelectedFilePath, StringComparison.OrdinalIgnoreCase)) : null;
                    SelectRom(match ?? _filteredRoms.FirstOrDefault() ?? _allRoms[0]);
                }
            }
            catch { }
        }

        private void SaveLibrary()
        {
            try
            {
                var data = new SavedLibraryData
                {
                    SelectedFilePath = _selectedRom?.FilePath,
                    AutoSaveEnabled = _autoSaveEnabled,
                    SmoothScaling = _smoothScaling,
                    StretchAspect = _stretchAspect,
                    HasSeenReleaseGuide = _hasSeenReleaseGuide,
                    KeyBindings = _bindings,
                    Roms = _allRoms.Select(r => new SavedRomItem
                    {
                        FilePath = r.FilePath, DisplayName = r.DisplayName, Platform = r.Platform, CoreName = r.CoreName, CoreDllName = r.CoreDllName,
                        AccentHex = r.AccentBrush is SolidColorBrush scb ? scb.Color.ToString() : "#FF453A",
                        IsFavorite = r.IsFavorite, LastPlayedUtc = r.LastPlayedUtc,
                        J2meResolution = r.J2meResolution, J2meResAutoDetected = r.J2meResAutoDetected, J2mePhoneLayout = r.J2mePhoneLayout,
                        J2meFps = r.J2meFps, J2mePointerMode = r.J2mePointerMode, J2meRotate = r.J2meRotate, J2meSound = r.J2meSound,
                        GpuRenderer = r.GpuRenderer
                    }).ToList()
                };
                File.WriteAllText(_libraryFile, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch { }
        }

        // ================= SAVE STATE, SRAM & CHEATS =================

        private static string GetSafeGameKey(RomEntry rom) => Regex.Replace($"{rom.Platform}_{rom.DisplayName}", @"[<>:""/\\|?*]", "_");
        private string GetAutoSavePath(RomEntry rom) => Path.Combine(_statesDir, $"{GetSafeGameKey(rom)}_autosave.state");
        private string GetSlotPath(RomEntry rom, int slot) => Path.Combine(_statesDir, $"{GetSafeGameKey(rom)}_slot{slot}.state");
        private string GetSramPath(RomEntry rom) => Path.Combine(_savesDir, $"{GetSafeGameKey(rom)}.srm");
        private string GetCheatsPath(RomEntry rom) => Path.Combine(_cheatsDir, $"{GetSafeGameKey(rom)}.json");

        private void LoadCheatsForRom(RomEntry rom)
        {
            _currentCheats.Clear();
            string path = GetCheatsPath(rom);
            if (File.Exists(path)) { try { var items = JsonSerializer.Deserialize<List<CheatEntry>>(File.ReadAllText(path)); if (items != null) foreach (var c in items) _currentCheats.Add(c); } catch { } }
            NoCheatsText.Visibility = _currentCheats.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SaveCheatsForRom(RomEntry rom) { try { File.WriteAllText(GetCheatsPath(rom), JsonSerializer.Serialize(_currentCheats.ToList(), new JsonSerializerOptions { WriteIndented = true })); } catch { } }

        private void SaveStateBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!_engine.IsRunning || _activeRom == null) return;
            AddDropdownMenu.Visibility = SpeedChipBar.Visibility = PausedOverlay.Visibility = Visibility.Collapsed;
            if (SaveSlotOverlay.Visibility == Visibility.Visible) { CloseSaveSlotOverlay(); return; }
            _engine.IsPaused = true;
            UpdateSaveSlotStatus(_activeRom, 1, SaveSlot1Status);
            UpdateSaveSlotStatus(_activeRom, 2, SaveSlot2Status);
            UpdateSaveSlotStatus(_activeRom, 3, SaveSlot3Status);
            SaveSlotOverlay.Visibility = Visibility.Visible;
        }

        private void UpdateSaveSlotStatus(RomEntry rom, int slot, TextBlock statusText)
        {
            string path = GetSlotPath(rom, slot);
            if (File.Exists(path)) { statusText.Text = $"{File.GetLastWriteTime(path):dd MMM, HH:mm}"; statusText.Foreground = SystemCatalog.CreateBrush("#64D2FF"); }
            else { statusText.Text = "Empty"; statusText.Foreground = SystemCatalog.CreateBrush("#6E6E75"); }
        }

        private void ManualSaveSlot_Click(object sender, RoutedEventArgs e)
        {
            if (!_engine.IsRunning || _activeRom == null) return;
            if (sender is FrameworkElement fe && fe.Tag is string tag && int.TryParse(tag, out int slot))
            {
                if (_engine.SaveState(GetSlotPath(_activeRom, slot), out string err)) { CloseSaveSlotOverlay(); ShowToast($"Saved to Slot {slot}"); }
                else ShowToast($"Save Failed: {err}", isWarning: true);
            }
        }

        private void ManualLoadSlot_Click(object sender, RoutedEventArgs e)
        {
            if (!_engine.IsRunning || _activeRom == null) return;
            if (sender is FrameworkElement fe && fe.Tag is string tag && int.TryParse(tag, out int slot))
            {
                string path = GetSlotPath(_activeRom, slot);
                if (!File.Exists(path)) { ShowToast($"Slot {slot} is empty", isWarning: true); return; }
                if (_engine.LoadState(path, out string err)) { _isManuallyPaused = false; UpdatePauseUI(); CloseSaveSlotOverlay(); ShowToast($"Loaded Slot {slot}"); }
                else ShowToast(err, isWarning: true);
            }
        }

        private void ManualDeleteSlot_Click(object sender, RoutedEventArgs e)
        {
            if (_activeRom == null) return;
            if (sender is FrameworkElement fe && fe.Tag is string tag && int.TryParse(tag, out int slot))
            {
                string path = GetSlotPath(_activeRom, slot);
                if (File.Exists(path))
                {
                    try { File.Delete(path); UpdateSaveSlotStatus(_activeRom, 1, SaveSlot1Status); UpdateSaveSlotStatus(_activeRom, 2, SaveSlot2Status); UpdateSaveSlotStatus(_activeRom, 3, SaveSlot3Status); ShowToast($"Deleted Slot {slot}"); }
                    catch { }
                }
                else ShowToast($"Slot {slot} is already empty");
            }
        }

        private void CloseSaveSlot_Click(object sender, RoutedEventArgs e) => CloseSaveSlotOverlay();

        private void CloseSaveSlotOverlay()
        {
            SaveSlotOverlay.Visibility = Visibility.Collapsed;
            if (_engine.IsRunning && !IsAnyModalOverlayOpen())
            { _engine.IsPaused = _isManuallyPaused; PausedOverlay.Visibility = _isManuallyPaused ? Visibility.Visible : Visibility.Collapsed; }
        }

        // ================= PREPARING PANEL =================

        private void OpenPrepPanel(RomEntry rom)
        {
            SelectRom(rom);
            PrepGameTitle.Text = rom.DisplayName;
            PrepGameSub.Text = rom.CoreLabel;
            RefreshPrepPanelUI(rom);
            if (rom.Platform != "J2ME" && !IsStandaloneCore(rom.CoreDllName))
            {
                LoadCheatsForRom(rom);
                CheatNameBox.Text = CheatCodeBox.Text = string.Empty;
            }
            PrepOverlay.Visibility = Visibility.Visible;
        }

        private void RefreshPrepPanelUI(RomEntry rom)
        {
            bool isJ2me = rom.Platform.Equals("J2ME", StringComparison.OrdinalIgnoreCase);
            bool isStandalone = IsStandaloneCore(rom.CoreDllName);
            bool coreReady = IsCoreInstalled(rom.CoreDllName);
            string? reqBiosKey = GetRequiredBiosKey(rom.Platform);
            bool needsBios = reqBiosKey != null && !SystemCatalog.IsBiosReady(reqBiosKey, _systemDir);
            bool canBoot = coreReady && !needsBios;

            StandardPrepSection.Visibility = (!isJ2me && !isStandalone) ? Visibility.Visible : Visibility.Collapsed;
            J2mePrepSection.Visibility = isJ2me ? Visibility.Visible : Visibility.Collapsed;
            StandalonePrepSection.Visibility = isStandalone ? Visibility.Visible : Visibility.Collapsed;
            PrepFreshBtn.Visibility = (!isJ2me && !isStandalone) ? Visibility.Visible : Visibility.Collapsed;

            if (!coreReady)
            {
                PrepCoreMissingBanner.Visibility = Visibility.Visible;
                PrepCoreMissingText.Text = isJ2me
                    ? "FreeJ2ME-Plus engine will be downloaded automatically — click Download below."
                    : $"{rom.CoreName} engine is not installed yet — click Download below to install automatically.";
            }
            else if (needsBios && reqBiosKey != null)
            {
                var pill = _biosPills.FirstOrDefault(p => p.BiosKey == reqBiosKey);
                PrepCoreMissingBanner.Visibility = Visibility.Visible;
                PrepCoreMissingText.Text = $"BIOS REQUIRED: {pill?.Title ?? rom.Platform} ({pill?.StatusDetail ?? pill?.RequirementHint}) — click Import below.";
            }
            else PrepCoreMissingBanner.Visibility = Visibility.Collapsed;

            if (isJ2me)
            {
                _isPopulatingPrep = true;
                var resList = J2meHost.Resolutions.ToList();
                if (!resList.Contains(rom.J2meResolution)) resList.Insert(0, rom.J2meResolution);
                J2meResCombo.ItemsSource = resList;
                J2meResCombo.SelectedItem = rom.J2meResolution;
                J2mePhoneCombo.SelectedItem = J2meHost.PhoneLayouts.Contains(rom.J2mePhoneLayout) ? rom.J2mePhoneLayout : "Standard";
                J2meFpsCombo.SelectedItem = J2meHost.FpsOptions.Contains(rom.J2meFps) ? rom.J2meFps : "Auto";
                J2mePointerCombo.SelectedItem = J2meHost.PointerOptions.Contains(rom.J2mePointerMode) ? rom.J2mePointerMode : "Touch";
                UpdateJ2meToggleButtons(rom);
                J2meResDetectedBadge.Text = rom.J2meResAutoDetected ? $"Auto-Detected ({rom.J2meResolution})" : "Default / Custom Resolution";
                J2meResDetectedBadge.Foreground = SystemCatalog.CreateBrush(rom.J2meResAutoDetected ? "#30D158" : "#8E8E93");
                _isPopulatingPrep = false;

                PrepLaunchBtn.Content = !coreReady ? "⬇  Download FreeJ2ME-Plus" : "▶  Launch Mobile Game";
            }
            else if (isStandalone)
            {
                _isPopulatingPrep = true;
                StandaloneGpuCombo.SelectedItem = StandaloneHost.GpuRenderers.Contains(rom.GpuRenderer) ? rom.GpuRenderer : "Auto";
                _isPopulatingPrep = false;

                StandalonePrepRendererSubText.Text = rom.Platform == "PS2"
                    ? "PCSX2 • Borderless Docked GPU (F1 Save / F3 Load)"
                    : $"{rom.CoreName} • Borderless Docked Hardware Viewport";
                bool showSysRow = rom.Platform is "PS2" or "Xbox" or "Symbian";
                StandalonePrepSysRow.Visibility = showSysRow ? Visibility.Visible : Visibility.Collapsed;
                if (showSysRow)
                {
                    string key = rom.Platform == "PS2" ? "ps2" : (rom.Platform == "Xbox" ? "xbox" : "symbian");
                    bool ready = SystemCatalog.IsBiosReady(key, _systemDir);
                    StandalonePrepSysTitleText.Text = rom.Platform == "PS2" ? "PlayStation 2 (Coming Soon) BIOS" : (rom.Platform == "Xbox" ? "XBOX BIOS & HDD FILES" : "SYMBIAN / N-GAGE FIRMWARE");
                    StandalonePrepSysStatusText.Text = rom.Platform == "PS2"
                        ? (ready ? "PS2 BIOS Ready ✓" : "Import PS2 BIOS (.bin / .rom0)")
                        : (rom.Platform == "Xbox" ? SystemCatalog.GetXboxMissingSummary(_xemuSystemDir) : (ready ? "Firmware Ready ✓" : "Import ROM / RPKG or setup in EKA2L1"));
                    StandalonePrepSysStatusText.Foreground = SystemCatalog.CreateBrush(ready ? "#30D158" : "#FFD452");
                }

                if (!coreReady) PrepLaunchBtn.Content = $"⬇  Download {rom.CoreName}";
                else if (needsBios) PrepLaunchBtn.Content = $"⬆  Import {rom.Platform} Files";
                else PrepLaunchBtn.Content = $"▶  Launch {rom.Platform}";
            }
            else
            {
                PrepAutoSaveBtn.Content = _autoSaveEnabled ? "Auto-Save: ON" : "Auto-Save: OFF";
                PrepAutoSaveBtn.Foreground = SystemCatalog.CreateBrush(_autoSaveEnabled ? "#30D158" : "#8E8E93");
                string autoPath = GetAutoSavePath(rom);
                bool hasAuto = File.Exists(autoPath);
                PrepAutoSaveStatus.Text = hasAuto ? $"Last saved: {File.GetLastWriteTime(autoPath):dd MMM, HH:mm}" : "No auto-save yet";

                if (!coreReady) PrepLaunchBtn.Content = $"⬇  Download {rom.CoreName}";
                else if (needsBios) PrepLaunchBtn.Content = $"⬆  Import {rom.Platform} BIOS";
                else PrepLaunchBtn.Content = (hasAuto && _autoSaveEnabled) ? "▶  Resume Auto-Save" : "▶  Launch Game";

                UpdatePrepSlotUI(rom, 1, PrepSlot1Btn, PrepSlot1Status, canBoot);
                UpdatePrepSlotUI(rom, 2, PrepSlot2Btn, PrepSlot2Status, canBoot);
                UpdatePrepSlotUI(rom, 3, PrepSlot3Btn, PrepSlot3Status, canBoot);
            }

            PrepFreshBtn.IsEnabled = canBoot;
            PrepLaunchBtn.IsEnabled = !_isDownloadingCore;
        }

        private void UpdatePrepSlotUI(RomEntry rom, int slot, Button btn, TextBlock statusText, bool canBoot)
        {
            string path = GetSlotPath(rom, slot);
            if (File.Exists(path)) { statusText.Text = $"{File.GetLastWriteTime(path):dd MMM, HH:mm}"; statusText.Foreground = SystemCatalog.CreateBrush("#64D2FF"); btn.IsEnabled = canBoot; }
            else { statusText.Text = "Empty"; statusText.Foreground = SystemCatalog.CreateBrush("#6E6E75"); btn.IsEnabled = false; }
        }

        private void ClosePrep_Click(object sender, RoutedEventArgs e) => PrepOverlay.Visibility = Visibility.Collapsed;
        private void PrepAutoSaveToggle_Click(object sender, RoutedEventArgs e) { _autoSaveEnabled = !_autoSaveEnabled; SaveLibrary(); if (_selectedRom != null) RefreshPrepPanelUI(_selectedRom); }
        private void PrepDeleteAutoSave_Click(object sender, RoutedEventArgs e) { if (_selectedRom != null && File.Exists(GetAutoSavePath(_selectedRom))) { TryDeleteFile(GetAutoSavePath(_selectedRom)); RefreshPrepPanelUI(_selectedRom); ShowToast("Auto-Save Deleted"); } }

        private async void PrepLaunch_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRom == null) return;
            if (!IsCoreInstalled(_selectedRom.CoreDllName))
            {
                var coreItem = _allCoreItems.FirstOrDefault(c => c.CoreId.Equals(_selectedRom.CoreDllName, StringComparison.OrdinalIgnoreCase));
                if (coreItem != null && !coreItem.IsBusy)
                {
                    PrepLaunchBtn.IsEnabled = false;
                    PrepLaunchBtn.Content = $"Installing {coreItem.EngineLabel}...";
                    bool ok = await DownloadAndInstallCoreAsync(coreItem);
                    if (_selectedRom != null) RefreshPrepPanelUI(_selectedRom);
                    if (!ok) ShowToast("Download failed — check internet connection", isWarning: true);
                }
                return;
            }

            string? reqBios = GetRequiredBiosKey(_selectedRom.Platform);
            if (reqBios != null && !SystemCatalog.IsBiosReady(reqBios, _systemDir))
            { ImportBiosForKey(reqBios); return; }

            bool usesLibretroStates = _selectedRom.Platform != "J2ME" && !IsStandaloneCore(_selectedRom.CoreDllName);
            string? stateToLoad = (usesLibretroStates && _autoSaveEnabled && File.Exists(GetAutoSavePath(_selectedRom))) ? GetAutoSavePath(_selectedRom) : null;
            PrepOverlay.Visibility = Visibility.Collapsed;
            string? launchToast = stateToLoad != null
                ? "Resumed from Auto-Save"
                : (_selectedRom.Platform == "J2ME" ? $"J2ME • {_selectedRom.J2meResolution}" : (IsStandaloneCore(_selectedRom.CoreDllName) ? $"{_selectedRom.Platform} • {_selectedRom.CoreName}" : null));
            LaunchRom(_selectedRom, stateToLoad, launchToast);
        }

        private void PrepStartFresh_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRom == null || !IsCoreInstalled(_selectedRom.CoreDllName)) return;
            string? reqBios = GetRequiredBiosKey(_selectedRom.Platform);
            if (reqBios != null && !SystemCatalog.IsBiosReady(reqBios, _systemDir)) return;
            PrepOverlay.Visibility = Visibility.Collapsed;
            LaunchRom(_selectedRom, null, "Started Fresh");
        }

        private void PrepLoadSlot_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRom == null || !IsCoreInstalled(_selectedRom.CoreDllName)) return;
            string? reqBios = GetRequiredBiosKey(_selectedRom.Platform);
            if (reqBios != null && !SystemCatalog.IsBiosReady(reqBios, _systemDir)) return;
            if (sender is FrameworkElement fe && fe.Tag is string tag && int.TryParse(tag, out int slot))
            {
                string path = GetSlotPath(_selectedRom, slot);
                if (!File.Exists(path)) return;
                PrepOverlay.Visibility = Visibility.Collapsed;
                LaunchRom(_selectedRom, path, $"Loaded Slot {slot}");
            }
        }

        private void PrepDeleteSlot_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRom == null) return;
            if (sender is FrameworkElement fe && fe.Tag is string tag && int.TryParse(tag, out int slot))
            {
                string p = GetSlotPath(_selectedRom, slot);
                if (File.Exists(p)) { TryDeleteFile(p); RefreshPrepPanelUI(_selectedRom); ShowToast($"Deleted Slot {slot}"); }
            }
        }

        private void AddCheat_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRom == null) return;
            string code = CheatCodeBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(code)) return;
            string name = string.IsNullOrWhiteSpace(CheatNameBox.Text) ? $"Cheat {_currentCheats.Count + 1}" : CheatNameBox.Text.Trim();
            _currentCheats.Add(new CheatEntry { Name = name, Code = code, Enabled = true });
            SaveCheatsForRom(_selectedRom);
            CheatNameBox.Text = CheatCodeBox.Text = string.Empty;
            NoCheatsText.Visibility = Visibility.Collapsed;
        }

        private void ToggleCheat_Click(object sender, RoutedEventArgs e) { if (_selectedRom != null && sender is Button btn && btn.Tag is CheatEntry c) { c.Enabled = !c.Enabled; SaveCheatsForRom(_selectedRom); } }
        private void RemoveCheat_Click(object sender, RoutedEventArgs e) { if (_selectedRom != null && sender is Button btn && btn.Tag is CheatEntry c) { _currentCheats.Remove(c); SaveCheatsForRom(_selectedRom); NoCheatsText.Visibility = _currentCheats.Count == 0 ? Visibility.Visible : Visibility.Collapsed; } }

        private void QuickSaveSlot_Click(object sender, RoutedEventArgs e)
        {
            if (!_engine.IsRunning || _activeRom == null) return;
            if (sender is Button btn && btn.Tag is string tag && int.TryParse(tag, out int slot))
            {
                if (_engine.SaveState(GetSlotPath(_activeRom, slot), out string err)) ShowToast($"Saved to Slot {slot}");
                else ShowToast($"Save Failed: {err}", isWarning: true);
            }
        }

        private void QuickLoadSlot_Click(object sender, RoutedEventArgs e)
        {
            if (!_engine.IsRunning || _activeRom == null) return;
            if (sender is Button btn && btn.Tag is string tag && int.TryParse(tag, out int slot))
            {
                if (_engine.LoadState(GetSlotPath(_activeRom, slot), out string err)) { _isManuallyPaused = false; UpdatePauseUI(); CloseSettingsOverlay(); ShowToast($"Loaded Slot {slot}"); }
                else ShowToast(err, isWarning: true);
            }
        }

        // ================= WINDOW CHROME & SMART ROM / ZIP IMPORT =================

        private void MainWindowBorder_SizeChanged(object sender, SizeChangedEventArgs e) { UpdateWindowClip(); UpdateJ2meWin7FrameLayout(); _standaloneHost.SyncBounds(); }
        private void UpdateWindowClip() { double w = MainWindowBorder.ActualWidth, h = MainWindowBorder.ActualHeight; if (w > 0 && h > 0) MainWindowBorder.Clip = new RectangleGeometry(new Rect(0, 0, w, h), WindowState == WindowState.Maximized ? 0 : 14, WindowState == WindowState.Maximized ? 0 : 14); }
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) { AddDropdownMenu.Visibility = Visibility.Collapsed; SyncDockedHosts(); if (e.ClickCount == 2) ToggleMaximize(); else if (e.LeftButton == MouseButtonState.Pressed) DragMove(); }
        private void Close_Click(object sender, RoutedEventArgs e) => Close();
        private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void Maximize_Click(object sender, RoutedEventArgs e) => ToggleMaximize();
        private void ToggleMaximize() => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

        private void Window_StateChanged(object sender, EventArgs e)
        {
            bool max = WindowState == WindowState.Maximized;
            MainWindowBorder.CornerRadius = new CornerRadius(max ? 0 : 14);
            TopBarBorder.CornerRadius = max ? new CornerRadius(0) : new CornerRadius(14, 14, 0, 0);
            BottomBarBorder.CornerRadius = max ? new CornerRadius(0) : new CornerRadius(0, 0, 14, 14);
            RootGrid.Margin = new Thickness(0);
            UpdateWindowClip();
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => { UpdateJ2meWin7FrameLayout(); _standaloneHost.SyncBounds(forceFrameChanged: true); }));
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            _batchCts?.Cancel();
            if (_engine.IsRunning && _activeRom != null && _autoSaveEnabled)
                _engine.SaveState(GetAutoSavePath(_activeRom), out _);
            _j2meHost.Dispose();
            _standaloneHost.Dispose();
            SaveLibrary();
            _engine.Dispose();
        }

        private void Viewport_MouseDown(object sender, MouseButtonEventArgs e) { if (AddDropdownMenu.Visibility == Visibility.Visible) { AddDropdownMenu.Visibility = Visibility.Collapsed; SyncDockedHosts(); } }
        private void AddMenuBtn_Click(object sender, RoutedEventArgs e) { AddDropdownMenu.Visibility = AddDropdownMenu.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible; SyncDockedHosts(); }

        private void AddFiles_Click(object sender, RoutedEventArgs e)
        {
            AddDropdownMenu.Visibility = Visibility.Collapsed; SyncDockedHosts();
            string allPatterns = string.Join(";", SystemCatalog.SupportedRomExtensions.Select(e => "*" + e).Append("*.zip"));
            var dlg = new OpenFileDialog
            {
                Title = "Select ROMs, Disc Images, Arcade/DOS ZIPs, Flash SWF, or J2ME JARs",
                Multiselect = true,
                Filter = $"Supported ROMs & Archives|{allPatterns}|All Files|*.*"
            };
            if (dlg.ShowDialog() == true) ImportPaths(dlg.FileNames);
        }

        private void AddFolder_Click(object sender, RoutedEventArgs e)
        {
            AddDropdownMenu.Visibility = Visibility.Collapsed; SyncDockedHosts();
            var dlg = new OpenFolderDialog { Title = "Select ROM Folder" };
            if (dlg.ShowDialog() == true && Directory.Exists(dlg.FolderName))
            {
                var files = Directory.EnumerateFiles(dlg.FolderName, "*.*", SearchOption.AllDirectories)
                    .Where(f => SystemCatalog.SupportedRomExtensions.Contains(Path.GetExtension(f)) || Path.GetExtension(f).Equals(".zip", StringComparison.OrdinalIgnoreCase)).ToArray();
                ImportPaths(files);
            }
        }

        private void ImportPaths(IEnumerable<string> paths)
        {
            var duplicates = new List<string>();
            var newlyAdded = new List<RomEntry>();
            int needsExtractCount = 0;
            int unsupportedCount = 0;

            foreach (string rawPath in paths)
            {
                if (!File.Exists(rawPath)) continue;
                string ext = Path.GetExtension(rawPath);

                if (ext.Equals(".rar", StringComparison.OrdinalIgnoreCase) || ext.Equals(".7z", StringComparison.OrdinalIgnoreCase))
                {
                    needsExtractCount++;
                }
                else if (ext.Equals(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    var (extractedConsoleRoms, directPlatform, containsDiscImage) = InspectAndHandleZip(rawPath);
                    if (containsDiscImage)
                    {
                        needsExtractCount++;
                    }
                    else if (extractedConsoleRoms.Count > 0)
                    {
                        foreach (string romPath in extractedConsoleRoms) TryAddRom(romPath, duplicates, newlyAdded);
                    }
                    else if (!string.IsNullOrEmpty(directPlatform))
                    {
                        TryAddRom(rawPath, duplicates, newlyAdded, forcedPlatform: directPlatform);
                    }
                    else
                    {
                        unsupportedCount++;
                    }
                }
                else if (SystemCatalog.SupportedRomExtensions.Contains(ext))
                {
                    TryAddRom(rawPath, duplicates, newlyAdded);
                }
                else
                {
                    unsupportedCount++;
                }
            }

            if (newlyAdded.Count > 0)
            {
                if (!_activeCategory.Equals("All", StringComparison.OrdinalIgnoreCase) && !newlyAdded.Any(r => MatchesCategory(r, _activeCategory)))
                { _activeCategory = "All"; UpdateCategoryPillStyles(); }
                ApplyLibraryFilter();
                SelectRom(newlyAdded[0]);
                SaveLibrary();
            }

            UpdateLibraryVisibility();
            foreach (var entry in newlyAdded) _ = LoadOrFetchCoverArtAsync(entry);
            if (duplicates.Count > 0) { DuplicateListText.Text = string.Join("\n", duplicates.Distinct(StringComparer.OrdinalIgnoreCase)); DuplicateOverlay.Visibility = Visibility.Visible; SyncDockedHosts(); }

            if (needsExtractCount > 0 && newlyAdded.Count == 0)
                ShowToast("Extract .rar / .7z / disc .zip first, then add the .iso / .chd / .cso file", isWarning: true);
            else if (needsExtractCount > 0)
                ShowToast($"Added {newlyAdded.Count} game{(newlyAdded.Count == 1 ? "" : "s")} • Extract .rar/.7z/disc .zip first", isWarning: true);
            else if (newlyAdded.Count > 0)
                ShowToast($"Added {newlyAdded.Count} game{(newlyAdded.Count == 1 ? "" : "s")} to Library");
            else if (unsupportedCount > 0 && duplicates.Count == 0)
                ShowToast("Unsupported file type — use .iso, .chd, .cso, or console ROMs", isWarning: true);
        }

        private (List<string> ExtractedConsoleRoms, string? DirectZipPlatform, bool ContainsDiscImage) InspectAndHandleZip(string zipPath)
        {
            var extracted = new List<string>();
            try
            {
                using var archive = ZipFile.OpenRead(zipPath);
                bool hasDiscImage = archive.Entries.Any(e =>
                {
                    if (string.IsNullOrEmpty(e.Name)) return false;
                    string eExt = Path.GetExtension(e.Name).ToLowerInvariant();
                    return eExt is ".iso" or ".chd" or ".cso" or ".cue" or ".pbp" or ".ccd" or ".gcm" or ".gcz" or ".rvz" or ".wbfs" or ".xiso" or ".gdi" or ".cdi" or ".3ds" or ".cci" or ".cxi" or ".cia";
                });
                if (hasDiscImage) return (extracted, null, true);

                var consoleEntries = archive.Entries
                    .Where(e => !string.IsNullOrEmpty(e.Name) &&
                                (SystemCatalog.ExtractableConsoleExtensions.Contains(Path.GetExtension(e.Name)) ||
                                 Path.GetExtension(e.Name).Equals(".jar", StringComparison.OrdinalIgnoreCase)))
                    .ToList();

                if (consoleEntries.Count > 0)
                {
                    foreach (var entry in consoleEntries)
                    {
                        string target = Path.Combine(_extractedDir, entry.Name);
                        if (!File.Exists(target)) entry.ExtractToFile(target, overwrite: false);
                        extracted.Add(target);
                    }
                    return (extracted, null, false);
                }

                bool looksLikeDos = archive.Entries.Any(e =>
                {
                    string ext = Path.GetExtension(e.Name).ToLowerInvariant();
                    return ext is ".exe" or ".com" or ".bat" or ".conf";
                }) || zipPath.Contains("dos", StringComparison.OrdinalIgnoreCase);

                if (looksLikeDos) return (extracted, "MS-DOS", false);
                if (archive.Entries.Any(e => !string.IsNullOrEmpty(e.Name))) return (extracted, "Arcade", false);
            }
            catch { }
            return (extracted, null, false);
        }

        private void TryAddRom(string filePath, List<string> duplicates, List<RomEntry> newlyAdded, string? forcedPlatform = null)
        {
            string displayName = Path.GetFileNameWithoutExtension(filePath);
            string ext = Path.GetExtension(filePath).ToLowerInvariant();
            if (_allRoms.Any(r => r.FilePath.Equals(filePath, StringComparison.OrdinalIgnoreCase) || (r.DisplayName.Equals(displayName, StringComparison.OrdinalIgnoreCase) && Path.GetExtension(r.FilePath).Equals(ext, StringComparison.OrdinalIgnoreCase))))
            { duplicates.Add(displayName); return; }

            var preset = !string.IsNullOrEmpty(forcedPlatform) && SystemCatalog.Platforms.TryGetValue(forcedPlatform, out var fp)
                ? fp : ResolvePlatformPreset(ext, filePath);

            var rom = new RomEntry
            {
                FilePath = filePath,
                DisplayName = displayName,
                Platform = preset.Platform,
                CoreName = preset.CoreName,
                CoreDllName = preset.CoreId,
                AccentBrush = SystemCatalog.CreateBrush(preset.AccentHex)
            };

            if (preset.Platform == "J2ME")
            {
                var meta = J2meHost.InspectJar(filePath);
                rom.J2meResolution = meta.Resolution;
                rom.J2meResAutoDetected = meta.AutoDetected;
                rom.J2mePhoneLayout = meta.PhoneLayout;
                TryExtractJ2meIcon(rom, meta.IconEntryPath);
            }

            _allRoms.Add(rom);
            newlyAdded.Add(rom);
        }

        private static PlatformPreset ResolvePlatformPreset(string ext, string? filePath = null)
        {
            string pathLower = filePath?.ToLowerInvariant() ?? string.Empty;

            if (ext is ".iso" or ".chd" or ".cue" or ".cso" or ".ccd")
            {
                if (pathLower.Contains("xbox360") || pathLower.Contains("xbox 360") || pathLower.Contains("x360")) return SystemCatalog.Platforms["Xbox 360"];
                if (pathLower.Contains("xiso") || pathLower.Contains("xbox")) return SystemCatalog.Platforms["Xbox"];
                if (pathLower.Contains("psp") || ext == ".cso" && pathLower.Contains("psp")) return SystemCatalog.Platforms["PSP"];
                if (pathLower.Contains("wii")) return SystemCatalog.Platforms["Wii"];
                if (pathLower.Contains("gamecube") || pathLower.Contains("gc\\") || pathLower.Contains("(gc)")) return SystemCatalog.Platforms["GameCube"];
                if (pathLower.Contains("dreamcast") || pathLower.Contains("\\dc\\")) return SystemCatalog.Platforms["Dreamcast"];
                if (pathLower.Contains("saturn")) return SystemCatalog.Platforms["Saturn"];
                if (pathLower.Contains("sega cd") || pathLower.Contains("segacd") || pathLower.Contains("mega cd")) return SystemCatalog.Platforms["Sega CD"];

                if (ext == ".cso") return SystemCatalog.Platforms["PSP"];

                if (ext is ".iso" or ".chd")
                {
                    bool largeDisc = false;
                    if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
                        try { if (new FileInfo(filePath).Length > 730L * 1024 * 1024 || pathLower.Contains("ps2")) largeDisc = true; } catch { }
                    return largeDisc ? SystemCatalog.Platforms["PS2"] : SystemCatalog.Platforms["PS1"];
                }
                return SystemCatalog.Platforms["PS1"];
            }

            string key = ext switch
            {
                ".nes" => "NES",
                ".fds" => "FDS",
                ".sfc" or ".smc" => "SNES",
                ".gba" => "GBA",
                ".gbc" => "GBC",
                ".gb" => "GB",
                ".nds" => "NDS",
                ".z64" or ".n64" or ".v64" => "N64",
                ".gcm" or ".gcz" or ".rvz" => pathLower.Contains("wii") ? "Wii" : "GameCube",
                ".wbfs" => "Wii",
                ".3ds" or ".cci" or ".cxi" or ".cia" => "3DS",
                ".vb" or ".vboy" => "Virtual Boy",
                ".min" => "Pokemon Mini",
                ".pbp" => pathLower.Contains("psp") ? "PSP" : "PS1",
                ".md" or ".gen" or ".smd" => "Genesis",
                ".sms" => "SMS",
                ".gg" => "GG",
                ".sg" => "SG-1000",
                ".32x" => "32X",
                ".gdi" or ".cdi" => "Dreamcast",
                ".xiso" => "Xbox",
                ".xex" or ".zar" => "Xbox 360",
                ".dosz" => "MS-DOS",
                ".wad" => "DOOM",
                ".pce" => "PCE",
                ".a26" => "A2600",
                ".a52" => "A5200",
                ".a78" => "A7800",
                ".lnx" => "Lynx",
                ".j64" or ".jag" => "Jaguar",
                ".ngp" => "NGP",
                ".ngc" => "NGC",
                ".ws" => "WS",
                ".wsc" => "WSC",
                ".d64" or ".t64" or ".prg" or ".crt" or ".tap" => "C64",
                ".adf" or ".lha" or ".hdf" or ".adz" or ".dms" => "Amiga",
                ".jar" => "J2ME",
                ".swf" => "Flash", ".apk" or ".xapk" => "Android",
                ".sis" or ".sisx" or ".n-gage" => "Symbian",
                _ => "Arcade"
            };
            return SystemCatalog.Platforms.TryGetValue(key, out var p) ? p : SystemCatalog.Platforms["NES"];
        }

        private void CloseDuplicateOverlay_Click(object sender, RoutedEventArgs e) { DuplicateOverlay.Visibility = Visibility.Collapsed; SyncDockedHosts(); }

        // ================= COVER ART, CHANGE GAME TYPE SUBMENU & CARD INTERACTION =================

        private string GetLocalCoverPath(RomEntry rom) => Path.Combine(_coversDir, GetSafeGameKey(rom) + ".png");

        private async Task LoadOrFetchCoverArtAsync(RomEntry rom)
        {
            string localPath = GetLocalCoverPath(rom);
            if (File.Exists(localPath))
            {
                var localBmp = await Task.Run(() => LoadFrozenBitmap(localPath));
                if (localBmp != null) { await Dispatcher.InvokeAsync(() => rom.CoverImage = localBmp); return; }
            }

            if (!SystemCatalog.Platforms.TryGetValue(rom.Platform, out var preset) || string.IsNullOrEmpty(preset.ThumbnailFolder)) return;

            var candidates = new List<string> { rom.DisplayName };
            string stripped = Regex.Replace(rom.DisplayName, @"\s*\[[^\]]*\]", "").Trim();
            if (!string.IsNullOrEmpty(stripped) && !stripped.Equals(rom.DisplayName, StringComparison.OrdinalIgnoreCase)) candidates.Add(stripped);

            foreach (string name in candidates)
            {
                try
                {
                    string url = $"https://thumbnails.libretro.com/{Uri.EscapeDataString(preset.ThumbnailFolder)}/Named_Boxarts/{Uri.EscapeDataString(Regex.Replace(name, @"[&*/:`<>?\\|]", "_"))}.png";
                    using var resp = await _http.GetAsync(url);
                    if (!resp.IsSuccessStatusCode) continue;
                    byte[] bytes = await resp.Content.ReadAsByteArrayAsync();
                    if (bytes.Length < 256) continue;
                    await File.WriteAllBytesAsync(localPath, bytes);
                    var bmp = LoadFrozenBitmapFromBytes(bytes);
                    if (bmp != null) { await Dispatcher.InvokeAsync(() => rom.CoverImage = bmp); return; }
                }
                catch { }
            }
        }

        private static BitmapImage? LoadFrozenBitmap(string filePath) { try { return LoadFrozenBitmapFromBytes(File.ReadAllBytes(filePath)); } catch { return null; } }
        private static BitmapImage? LoadFrozenBitmapFromBytes(byte[] bytes)
        {
            try { using var ms = new MemoryStream(bytes); var b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 280; b.StreamSource = ms; b.EndInit(); b.Freeze(); return b; }
            catch { return null; }
        }

        private void RomCard_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is RomEntry rom)
            {
                SelectRom(rom);
                SaveLibrary();
                if (e.ClickCount == 2)
                {
                    e.Handled = true;
                    QuickLaunchRom(rom);
                }
            }
        }

        private void QuickLaunchRom(RomEntry rom)
        {
            if (IsAnyGameRunning) return;
            SelectRom(rom);
            SaveLibrary();

            string? reqBios = GetRequiredBiosKey(rom.Platform);
            bool coreReady = IsCoreInstalled(rom.CoreDllName);
            bool biosReady = reqBios == null || SystemCatalog.IsBiosReady(reqBios, _systemDir);
            if (!coreReady || !biosReady)
            {
                OpenPrepPanel(rom);
                return;
            }

            bool usesLibretroStates = rom.Platform != "J2ME" && !IsStandaloneCore(rom.CoreDllName);
            if (usesLibretroStates) LoadCheatsForRom(rom);

            string? stateToLoad = (usesLibretroStates && _autoSaveEnabled && File.Exists(GetAutoSavePath(rom)))
                ? GetAutoSavePath(rom)
                : null;
            string? launchToast = stateToLoad != null
                ? "Resumed from Auto-Save"
                : (rom.Platform == "J2ME" ? $"J2ME • {rom.J2meResolution}" : (IsStandaloneCore(rom.CoreDllName) ? $"{rom.Platform} • {rom.CoreName}" : null));

            LaunchRom(rom, stateToLoad, launchToast);
        }
        private void SelectRom(RomEntry? rom) { if (_selectedRom != null) _selectedRom.IsSelected = false; _selectedRom = rom; if (_selectedRom != null) _selectedRom.IsSelected = true; UpdateBottomStatusReadout(); }
        private void ContextPlay_Click(object sender, RoutedEventArgs e) { if (sender is MenuItem mi && mi.Tag is RomEntry rom) { SelectRom(rom); SaveLibrary(); OpenPrepPanel(rom); } }

        private void ContextToggleFavorite_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not MenuItem mi || mi.Tag is not RomEntry rom) return;
            rom.IsFavorite = !rom.IsFavorite;
            SaveLibrary();
            ApplyLibraryFilter();
            ShowToast(rom.IsFavorite ? $"Added {rom.DisplayName} to Favorites" : "Removed from Favorites");
        }

        private void ChangeGameType_SubmenuOpened(object sender, RoutedEventArgs e)
        {
            if (sender is not MenuItem parent || parent.Tag is not RomEntry rom) return;
            parent.Items.Clear();
            var itemStyle = (Style)FindResource("DarkMenuItem");

            foreach (string key in SystemCatalog.ChangeTypeOrder)
            {
                if (!SystemCatalog.Platforms.TryGetValue(key, out var preset)) continue;
                bool isCurrent = rom.Platform.Equals(preset.Platform, StringComparison.OrdinalIgnoreCase);
                var sub = new MenuItem
                {
                    Header = isCurrent ? $"✓  {preset.Platform} ({preset.CoreName})" : $"{preset.Platform} ({preset.CoreName})",
                    Style = itemStyle,
                    Foreground = SystemCatalog.CreateBrush(isCurrent ? "#30D158" : "#F2F2F7")
                };
                sub.Click += (_, _) =>
                {
                    rom.Platform = preset.Platform;
                    rom.CoreName = preset.CoreName;
                    rom.CoreDllName = preset.CoreId;
                    rom.AccentBrush = SystemCatalog.CreateBrush(preset.AccentHex);
                    SaveLibrary();
                    ApplyLibraryFilter();
                    UpdateBottomStatusReadout();
                    _ = LoadOrFetchCoverArtAsync(rom);
                    ShowToast($"Switched to {preset.Platform} ({preset.CoreName})");
                };
                parent.Items.Add(sub);
            }
        }

        private void ContextSetCover_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem mi && mi.Tag is RomEntry rom)
            {
                var dlg = new OpenFileDialog { Title = $"Select Cover Art for {rom.DisplayName}", Filter = "Image Files|*.png;*.jpg;*.jpeg;*.webp;*.bmp" };
                if (dlg.ShowDialog() == true) { try { string p = GetLocalCoverPath(rom); File.Copy(dlg.FileName, p, true); var b = LoadFrozenBitmap(p); if (b != null) rom.CoverImage = b; } catch { } }
            }
        }

        private void ContextRemove_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem mi && mi.Tag is RomEntry rom)
            { _allRoms.Remove(rom); ApplyLibraryFilter(); if (_selectedRom == rom) SelectRom(_filteredRoms.FirstOrDefault() ?? _allRoms.FirstOrDefault()); SaveLibrary(); UpdateLibraryVisibility(); }
        }

        private void UpdateBottomStatusReadout()
        {
            if (_standaloneHost.IsRunning && _activeRom != null)
            {
                BottomLeftStatusPanel.Visibility = Visibility.Visible;
                BottomStatusTitle.Text = _activeRom.DisplayName;
                BottomStatusSub.Text = $"Playing • {_activeRom.Platform} ({_activeRom.CoreName})";
                StatusDot.Fill = SystemCatalog.CreateBrush("#30D158");
            }
            else if (_j2meHost.IsRunning && _activeRom != null)
            {
                BottomLeftStatusPanel.Visibility = Visibility.Visible;
                BottomStatusTitle.Text = _activeRom.DisplayName;
                BottomStatusSub.Text = $"Playing • J2ME ({_activeRom.J2meResolution})";
                StatusDot.Fill = SystemCatalog.CreateBrush("#30D158");
            }
            else if (_engine.IsRunning && _activeRom != null)
            {
                BottomLeftStatusPanel.Visibility = Visibility.Visible;
                BottomStatusTitle.Text = _activeRom.DisplayName;
                BottomStatusSub.Text = _isManuallyPaused ? $"Paused • {_activeRom.Platform}" : $"Playing • {_activeRom.CoreLabel}";
                StatusDot.Fill = SystemCatalog.CreateBrush(_isManuallyPaused ? "#FFD452" : "#30D158");
            }
            else if (_selectedRom != null && _filteredRoms.Contains(_selectedRom))
            {
                BottomLeftStatusPanel.Visibility = Visibility.Visible;
                BottomStatusTitle.Text = _selectedRom.DisplayName;
                BottomStatusSub.Text = _selectedRom.CoreLabel;
                StatusDot.Fill = SystemCatalog.CreateBrush("#5E5E68");
            }
            else BottomLeftStatusPanel.Visibility = Visibility.Collapsed;
        }

        private void UpdateLibraryVisibility()
        {
            bool libretroRunning = _engine.IsRunning;
            bool j2meRunning = _j2meHost.IsRunning;
            bool standaloneRunning = _standaloneHost.IsRunning;
            bool anyRunning = libretroRunning || j2meRunning || standaloneRunning;
            bool speedOpen = SpeedChipBar.Visibility == Visibility.Visible;

            SpeedToggleBtn.Visibility = (!j2meRunning && !standaloneRunning) ? Visibility.Visible : Visibility.Collapsed;
            if (j2meRunning || standaloneRunning) SpeedChipBar.Visibility = Visibility.Collapsed;

            SaveStateBtn.Visibility = libretroRunning && !speedOpen ? Visibility.Visible : Visibility.Collapsed;
            J2meKeypadBtn.Visibility = j2meRunning && !speedOpen ? Visibility.Visible : Visibility.Collapsed;
            ScreenshotBtn.Visibility = anyRunning && !speedOpen ? Visibility.Visible : Visibility.Collapsed;
            PauseResumeBtn.Visibility = libretroRunning ? Visibility.Visible : Visibility.Collapsed;
            PlayStopBtn.IsEnabled = anyRunning || _filteredRoms.Count > 0;

            GameScreen.Visibility = libretroRunning ? Visibility.Visible : Visibility.Collapsed;
            J2meWin7Frame.Visibility = j2meRunning ? Visibility.Visible : Visibility.Collapsed;
            StandaloneBootingPanel.IsHitTestVisible = false; StandaloneBootingPanel.Visibility = standaloneRunning ? Visibility.Visible : Visibility.Collapsed;

            bool hasAnyCore = _allCoreItems.Any(c => c.IsInstalled);
            bool showSearch = !anyRunning && hasAnyCore && _allRoms.Count > 0;
            bool isFiltered = !_activeCategory.Equals("All", StringComparison.OrdinalIgnoreCase);

            SearchPillBorder.Visibility = showSearch ? Visibility.Visible : Visibility.Collapsed;
            RightCoresHoverZone.Visibility = (!anyRunning && hasAnyCore) ? Visibility.Visible : Visibility.Collapsed;
            if (anyRunning)
            {
                RightCoresFloatingPanel.Visibility = Visibility.Collapsed;
                RightCoresPeekTab.Visibility = Visibility.Visible;
            }

            if (anyRunning)
            {
                EmptyStatePanel.Visibility = FloatingCategoryBar.Visibility = LibraryScrollViewer.Visibility = FilteredEmptyPanel.Visibility = Visibility.Collapsed;
                GameViewportGrid.Visibility = Visibility.Visible;
            }
            else if (_allRoms.Count > 0)
            {
                EmptyStatePanel.Visibility = GameViewportGrid.Visibility = Visibility.Collapsed;
                FloatingCategoryBar.Visibility = (!hasAnyCore || showSearch || isFiltered) ? Visibility.Visible : Visibility.Collapsed;
                if (_filteredRoms.Count > 0) { LibraryScrollViewer.Visibility = Visibility.Visible; FilteredEmptyPanel.Visibility = Visibility.Collapsed; }
                else { LibraryScrollViewer.Visibility = Visibility.Collapsed; FilteredEmptyText.Text = string.IsNullOrEmpty(_searchQuery) ? (_activeCategory == "Favorites" ? "No favorite games yet (right-click a game to star)" : $"No {_activeCategory} ROMs uploaded yet") : $"No ROMs matching \"{_searchQuery}\""; FilteredEmptyPanel.Visibility = Visibility.Visible; }
            }
            else
            {
                EmptyStatePanel.Visibility = Visibility.Visible;
                FloatingCategoryBar.Visibility = !hasAnyCore ? Visibility.Visible : Visibility.Collapsed;
                LibraryScrollViewer.Visibility = FilteredEmptyPanel.Visibility = GameViewportGrid.Visibility = Visibility.Collapsed;
            }
            UpdateBottomStatusReadout();
        }

        // ================= PLAY / PAUSE / STOP & SETTINGS =================

        private void PlayStop_Click(object sender, RoutedEventArgs e)
        {
            if (IsAnyGameRunning) { StopGame(); return; }
            if (_filteredRoms.Count == 0) return;
            if (_selectedRom == null || !_filteredRoms.Contains(_selectedRom)) SelectRom(_filteredRoms[0]);
            if (_selectedRom != null) OpenPrepPanel(_selectedRom);
        }

        private void PauseResume_Click(object sender, RoutedEventArgs e) { if (_engine.IsRunning) ToggleManualPause(); }
        private void ToggleManualPause() { _isManuallyPaused = !_isManuallyPaused; _engine.IsPaused = _isManuallyPaused; UpdatePauseUI(); }

        private void UpdatePauseUI()
        {
            PauseIconPanel.Visibility = _isManuallyPaused ? Visibility.Collapsed : Visibility.Visible;
            ResumeIconPath.Visibility = _isManuallyPaused ? Visibility.Visible : Visibility.Collapsed;
            PausedOverlay.Visibility = (_engine.IsRunning && _isManuallyPaused && !IsAnyModalOverlayOpen()) ? Visibility.Visible : Visibility.Collapsed;
            UpdateBottomStatusReadout();
        }

        private void SetPlayStopUiToPlaying() { PlayIconPath.Visibility = Visibility.Collapsed; StopIconRect.Visibility = Visibility.Visible; PlayStopLabel.Text = "Stop"; PlayStopBtn.MinWidth = 84; }
        private void ResetPlayStopUiToIdle() { PlayIconPath.Visibility = Visibility.Visible; StopIconRect.Visibility = Visibility.Collapsed; PlayStopLabel.Text = "Play"; PlayStopBtn.MinWidth = 96; }

        private void LaunchRom(RomEntry rom, string? stateFileToLoad, string? toastMsg)
        {
            rom.LastPlayedUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            SaveLibrary();

            if (IsStandaloneCore(rom.CoreDllName))
            {
                if (_engine.IsRunning) _engine.Stop();
                _j2meHost.Stop();
                GameScreen.Source = null;
                J2meWin7Frame.Visibility = Visibility.Collapsed;
                J2meKeypadPanel.Visibility = Visibility.Collapsed;

                _standaloneHost.SetViewport(GameViewportGrid);
                StandaloneBootingTitleText.Text = $"{rom.Platform.ToUpperInvariant()}  •  {rom.CoreName}";
                StandaloneBootingSubText.Text = $"Booting {rom.DisplayName}...";
                _standaloneHost.SetAudio(_engine.Volume, _engine.IsMuted);

                if (_standaloneHost.Start(_runtimeRootDir, _systemDir, rom.CoreDllName, rom.FilePath, rom.GpuRenderer, out string gpuErr))
                {
                    _activeRom = rom;
                    _isManuallyPaused = false;
                    SetPlayStopUiToPlaying();
                    UpdatePauseUI();
                    UpdateLibraryVisibility();
                    Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => { UpdateJ2meWin7FrameLayout(); _standaloneHost.SyncBounds(forceFrameChanged: true); }));
                    if (!string.IsNullOrEmpty(toastMsg)) ShowToast(toastMsg);
                }
                else MessageBox.Show(gpuErr, "GREY.EMU", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (rom.Platform == "J2ME")
            {
                if (_engine.IsRunning) _engine.Stop();
                _standaloneHost.Stop();
                GameScreen.Source = null;
                StandaloneBootingPanel.Visibility = Visibility.Collapsed;
                J2meKeypadPanel.Visibility = Visibility.Collapsed;
                J2meWin7TitleText.Text = rom.DisplayName;
                _j2meHost.SetAudio(_engine.Volume, _engine.IsMuted);

                if (_j2meHost.Start(_systemDir, _runtimeJreDir, rom.FilePath, rom.J2meResolution, rom.J2meRotate, out string j2meErr))
                {
                    _activeRom = rom;
                    _isManuallyPaused = false;
                    SetPlayStopUiToPlaying();
                    UpdatePauseUI();
                    UpdateLibraryVisibility();
                    Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => UpdateJ2meWin7FrameLayout()));
                    if (!string.IsNullOrEmpty(toastMsg)) ShowToast(toastMsg);
                }
                else MessageBox.Show(j2meErr, "GREY.EMU", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            _j2meHost.Stop();
            _standaloneHost.Stop();
            J2meWin7Frame.Visibility = Visibility.Collapsed;
            StandaloneBootingPanel.Visibility = Visibility.Collapsed;
            string corePath = Path.Combine(_coresDir, rom.CoreDllName);
            if (_engine.Start(corePath, rom.FilePath, GetSramPath(rom), out string error))
            {
                _activeRom = rom;
                _isManuallyPaused = false;
                J2meKeypadPanel.Visibility = Visibility.Collapsed;
                SetPlayStopUiToPlaying();
                UpdatePauseUI();
                UpdateLibraryVisibility();

                if (_currentCheats.Count > 0) _engine.ApplyCheats(_currentCheats.Select(c => (c.Enabled, c.Code)));
                if (!string.IsNullOrEmpty(stateFileToLoad) && File.Exists(stateFileToLoad)) _engine.LoadState(stateFileToLoad, out _);
                if (!string.IsNullOrEmpty(toastMsg)) ShowToast(toastMsg);
            }
            else MessageBox.Show(error, "GREY.EMU", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private void StopGame()
        {
            if (_standaloneHost.IsRunning)
            {
                _standaloneHost.Stop();
                _activeRom = null;
                StandaloneBootingPanel.Visibility = Visibility.Collapsed;
                J2meWin7Frame.Visibility = Visibility.Collapsed;
                ResetPlayStopUiToIdle();
                ApplyLibraryFilter();
                return;
            }

            if (_j2meHost.IsRunning)
            {
                _j2meHost.Stop();
                _activeRom = null;
                J2meWin7Frame.Visibility = Visibility.Collapsed;
                J2meKeypadPanel.Visibility = Visibility.Collapsed;
                ResetPlayStopUiToIdle();
                ApplyLibraryFilter();
                return;
            }

            if (_engine.IsRunning && _activeRom != null && _autoSaveEnabled && _engine.SaveState(GetAutoSavePath(_activeRom), out _))
                ShowToast("Auto-Saved Progress");

            _isManuallyPaused = false;
            PausedOverlay.Visibility = SaveSlotOverlay.Visibility = J2meWin7Frame.Visibility = J2meKeypadPanel.Visibility = StandaloneBootingPanel.Visibility = Visibility.Collapsed;
            _engine.Stop();
            _activeRom = null;
            GameScreen.Source = null;
            ResetPlayStopUiToIdle();
            UpdatePauseUI();
            ApplyLibraryFilter();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (_listeningRow != null) return;
            if (e.Key == Key.Escape)
            {
                if (ConfirmDeleteBiosOverlay.Visibility == Visibility.Visible) ConfirmDeleteBiosOverlay.Visibility = Visibility.Collapsed;
                else if (ReleaseNotesOverlay.Visibility == Visibility.Visible) CloseReleaseNotes_Click(this, new RoutedEventArgs());
                else if (ResetAppOverlay.Visibility == Visibility.Visible) CloseResetApp_Click(this, new RoutedEventArgs());
                else if (KeyBindingsOverlay.Visibility == Visibility.Visible) CloseKeyBindings_Click(this, new RoutedEventArgs());
                else if (CoreManagerOverlay.Visibility == Visibility.Visible) CloseCoreManager_Click(this, new RoutedEventArgs());
                else if (SaveSlotOverlay.Visibility == Visibility.Visible) CloseSaveSlotOverlay();
                else if (SettingsOverlay.Visibility == Visibility.Visible) CloseSettingsOverlay();
                else if (PrepOverlay.Visibility == Visibility.Visible) PrepOverlay.Visibility = Visibility.Collapsed;
                else if (DuplicateOverlay.Visibility == Visibility.Visible) { DuplicateOverlay.Visibility = Visibility.Collapsed; SyncDockedHosts(); }
                else if (_engine.IsRunning && _isManuallyPaused) ToggleManualPause();
                else if (IsAnyGameRunning) StopGame();
                return;
            }

            bool anyOverlay = IsAnyModalOverlayOpen();
            if (IsAnyGameRunning && !anyOverlay && e.Key == Key.F12)
            {
                CaptureGameScreenshot();
                e.Handled = true;
                return;
            }

            if (_engine.IsRunning && _activeRom != null && !anyOverlay)
            {
                int vk = ExtractVirtualKey(e);
                if (vk == _bindings.Pause) ToggleManualPause();
                else if (vk == _bindings.QuickSave)
                {
                    if (_engine.SaveState(GetSlotPath(_activeRom, 1), out string err)) ShowToast("Quick Saved (Slot 1)");
                    else ShowToast($"Save Failed: {err}", isWarning: true);
                }
                else if (vk == _bindings.QuickLoad)
                {
                    if (_engine.LoadState(GetSlotPath(_activeRom, 1), out string err)) { _isManuallyPaused = false; _engine.IsPaused = false; UpdatePauseUI(); ShowToast("Quick Loaded (Slot 1)"); }
                    else ShowToast(err, isWarning: true);
                }
            }
            else if (!IsAnyGameRunning && !anyOverlay && !LibrarySearchBox.IsKeyboardFocused && _filteredRoms.Count > 0)
            {
                if (e.Key == Key.Enter && _selectedRom != null) { OpenPrepPanel(_selectedRom); e.Handled = true; }
                else if (e.Key is Key.Right or Key.Left)
                {
                    int idx = _selectedRom != null ? _filteredRoms.IndexOf(_selectedRom) : -1;
                    int next = e.Key == Key.Right ? Math.Min(_filteredRoms.Count - 1, idx + 1) : Math.Max(0, idx - 1);
                    if (next >= 0 && next < _filteredRoms.Count) { SelectRom(_filteredRoms[next]); SaveLibrary(); e.Handled = true; }
                }
            }
        }

        private void SpeedToggle_Click(object sender, RoutedEventArgs e) { SpeedChipBar.Visibility = SpeedChipBar.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible; UpdateLibraryVisibility(); }

        private void SpeedChip_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string tagStr && double.TryParse(tagStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double mult))
            { _engine.SpeedMultiplier = mult; SpeedToggleText.Text = btn.Content?.ToString() ?? "1x"; SpeedChipBar.Visibility = Visibility.Collapsed; UpdateLibraryVisibility(); }
        }

        private void SettingsBtn_Click(object sender, RoutedEventArgs e)
        {
            AddDropdownMenu.Visibility = SaveSlotOverlay.Visibility = CoreManagerOverlay.Visibility = KeyBindingsOverlay.Visibility = ResetAppOverlay.Visibility = ReleaseNotesOverlay.Visibility = PausedOverlay.Visibility = Visibility.Collapsed;
            if (SettingsOverlay.Visibility == Visibility.Visible) { CloseSettingsOverlay(); return; }
            if (_engine.IsRunning) _engine.IsPaused = true;

            _uiGamepadProbe.Poll();
            bool padConnected = _engine.IsGamepadConnected || _uiGamepadProbe.IsConnected;
            GamepadStatusText.Text = padConnected ? "Gamepad: Connected ✓" : "Gamepad: Not Detected";
            GamepadStatusText.Foreground = SystemCatalog.CreateBrush(padConnected ? "#30D158" : "#767682");

            RefreshCoreStatuses();
            UpdateAndroidInternetBadge();
            InGameStatesSection.Visibility = _engine.IsRunning ? Visibility.Visible : Visibility.Collapsed;
            SettingsOverlay.Visibility = Visibility.Visible;
            SyncDockedHosts();
        }

        private void CloseSettings_Click(object sender, RoutedEventArgs e) => CloseSettingsOverlay();

        private void UpdateAndroidInternetBadge()
        {
            if (SettingsAndroidNetBadge == null) return;
            bool on = AndroidHost.IsInternetEnabled(_runtimeRootDir);
            SettingsAndroidNetBadge.Text = on ? "ON • Online" : "OFF • No Ads";
            SettingsAndroidNetBadge.Foreground = SystemCatalog.CreateBrush(on ? "#30D158" : "#FF5449");
        }

        private async void AndroidInternetToggle_Click(object sender, RoutedEventArgs e)
        {
            bool next = !AndroidHost.IsInternetEnabled(_runtimeRootDir);
            AndroidHost.SaveInternetPreference(_runtimeRootDir, next);
            UpdateAndroidInternetBadge();
            ShowToast(next ? "Android Internet ON" : "Android Internet OFF (No Ads)");
            await AndroidHost.ApplyInternetStateAsync(_runtimeRootDir, next);
        }

        private async void CheckUpdatesBtn_Click(object sender, RoutedEventArgs e)
        {
            if (CheckUpdatesBtn == null || !CheckUpdatesBtn.IsEnabled) return;

            CheckUpdatesBtn.IsEnabled = false;
            SettingsUpdateBadge.Text = "Checking...";
            SettingsUpdateBadge.Foreground = SystemCatalog.CreateBrush("#FFD452");

            try
            {
                var result = await UpdateChecker.CheckForUpdatesAsync();
                switch (result.Status)
                {
                    case UpdateStatus.UpdateAvailable:
                        SettingsUpdateBadge.Text = $"{result.LatestTag} Available!";
                        SettingsUpdateBadge.Foreground = SystemCatalog.CreateBrush("#FF5449");
                        ShowToast($"Update {result.LatestTag} is available!");
                        UpdateChecker.PromptAndOpenUpdate(result);
                        break;

                    case UpdateStatus.UpToDate:
                        SettingsUpdateBadge.Text = $"v{UpdateChecker.CurrentVersion} • Up to Date ✓";
                        SettingsUpdateBadge.Foreground = SystemCatalog.CreateBrush("#30D158");
                        ShowToast($"GREY.EMU v{UpdateChecker.CurrentVersion} is up to date ✓");
                        break;

                    default:
                        SettingsUpdateBadge.Text = $"v{UpdateChecker.CurrentVersion} • Retry ›";
                        SettingsUpdateBadge.Foreground = SystemCatalog.CreateBrush("#FF5449");
                        ShowToast($"Update check failed: {result.ErrorMessage}", isWarning: true);
                        break;
                }
            }
            finally
            {
                CheckUpdatesBtn.IsEnabled = true;
            }
        }

        private void CloseSettingsOverlay()
        {
            SettingsOverlay.Visibility = Visibility.Collapsed;
            if (_engine.IsRunning) { _engine.IsPaused = _isManuallyPaused; PausedOverlay.Visibility = _isManuallyPaused ? Visibility.Visible : Visibility.Collapsed; }
            SyncDockedHosts();
        }

        private void DpadMode_Click(object sender, RoutedEventArgs e) { _bindings = KeyBindingsConfig.CreateDefaultDpad(); ApplyKeyBindingsToEngineAndUI(); SaveLibrary(); ShowToast("Switched to D-Pad preset"); }
        private void WasdMode_Click(object sender, RoutedEventArgs e) { _bindings = KeyBindingsConfig.CreateDefaultWasd(); ApplyKeyBindingsToEngineAndUI(); SaveLibrary(); ShowToast("Switched to WASD preset"); }

        private void MuteToggle_Click(object sender, RoutedEventArgs e)
        {
            _engine.IsMuted = !_engine.IsMuted;
            _j2meHost.SetAudio(_engine.Volume, _engine.IsMuted);
            _standaloneHost.SetAudio(_engine.Volume, _engine.IsMuted);
            SoundOnIcon.Visibility = _engine.IsMuted ? Visibility.Collapsed : Visibility.Visible;
            SoundOffIcon.Visibility = _engine.IsMuted ? Visibility.Visible : Visibility.Collapsed;
            MuteLabelText.Text = _engine.IsMuted ? "Muted" : "On";
            MuteLabelText.Foreground = SystemCatalog.CreateBrush(_engine.IsMuted ? "#FF5449" : "#F2F2F7");
        }

        private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_engine == null || VolumePercentText == null) return;
            int pct = (int)Math.Round(e.NewValue);
            _engine.Volume = pct / 100f;
            _j2meHost.SetAudio(_engine.Volume, _engine.IsMuted);
            _standaloneHost.SetAudio(_engine.Volume, _engine.IsMuted);
            VolumePercentText.Text = $"{pct}%";
        }
    }
}