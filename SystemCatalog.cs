using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GreyEmu
{
    public enum CoreEngineKind
    {
        Libretro,
        J2me,
        Standalone
    }

    public enum XboxSystemFileKind
    {
        Invalid,
        Mcpx,
        FlashBios,
        Hdd
    }

    public sealed class CoreCatalogItem : INotifyPropertyChanged
    {
        private bool _isInstalled, _isBusy, _isProgressIndeterminate;
        private double _downloadProgress;
        private string? _customStatus;
        private ImageSource? _iconImage;

        public string CoreId { get; init; } = string.Empty;
        public string DisplayName { get; init; } = string.Empty;
        public string EngineLabel { get; init; } = string.Empty;
        public string PlatformsLabel { get; init; } = string.Empty;
        public string ShortBadge { get; init; } = string.Empty;
        public string AccentHex { get; init; } = "#64D2FF";
        public CoreEngineKind Kind { get; init; } = CoreEngineKind.Libretro;
        public string[] IconCandidates { get; init; } = Array.Empty<string>();
        public string[] Categories { get; init; } = Array.Empty<string>();

        public Brush AccentBrush => SystemCatalog.CreateBrush(AccentHex);

        public ImageSource? IconImage
        {
            get => _iconImage;
            set
            {
                if (!ReferenceEquals(_iconImage, value))
                {
                    _iconImage = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(FallbackBadgeVisibility));
                }
            }
        }
        public Visibility FallbackBadgeVisibility => _iconImage == null ? Visibility.Visible : Visibility.Collapsed;

        public bool IsInstalled { get => _isInstalled; set { _isInstalled = value; NotifyAll(); } }
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                _isBusy = value;
                if (!value)
                {
                    _downloadProgress = 0;
                    _isProgressIndeterminate = false;
                }
                NotifyAll();
            }
        }

        public double DownloadProgress
        {
            get => _downloadProgress;
            set
            {
                double clamped = Math.Clamp(value, 0, 100);
                if (Math.Abs(_downloadProgress - clamped) > 0.1)
                {
                    _downloadProgress = clamped;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsProgressIndeterminate
        {
            get => _isProgressIndeterminate;
            set
            {
                if (_isProgressIndeterminate != value)
                {
                    _isProgressIndeterminate = value;
                    OnPropertyChanged();
                }
            }
        }

        public Visibility ProgressVisibility => IsBusy ? Visibility.Visible : Visibility.Collapsed;

        public string? CustomStatus { get => _customStatus; set { _customStatus = value; NotifyAll(); } }
        public bool ActionEnabled => !IsBusy;
        public string ActionText => IsBusy ? "..." : (IsInstalled ? "Update" : "Install");
        public Visibility DeleteVisibility => (IsInstalled && !IsBusy) ? Visibility.Visible : Visibility.Collapsed;
        public string StatusText => !string.IsNullOrEmpty(CustomStatus) ? CustomStatus : (IsInstalled ? "Installed" : "Not Installed");
        public Brush StatusBrush => SystemCatalog.CreateBrush(IsBusy ? "#FFD452" : (IsInstalled ? "#30D158" : "#767680"));

        public void SetProgress(double? percent)
        {
            if (percent.HasValue)
            {
                IsProgressIndeterminate = false;
                DownloadProgress = percent.Value;
            }
            else
            {
                IsProgressIndeterminate = true;
            }
        }

        private void NotifyAll()
        {
            OnPropertyChanged(nameof(IsInstalled)); OnPropertyChanged(nameof(IsBusy)); OnPropertyChanged(nameof(ActionEnabled));
            OnPropertyChanged(nameof(ActionText)); OnPropertyChanged(nameof(DeleteVisibility)); OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(StatusBrush)); OnPropertyChanged(nameof(ProgressVisibility));
            OnPropertyChanged(nameof(DownloadProgress)); OnPropertyChanged(nameof(IsProgressIndeterminate));
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public sealed class DrawerCategoryItem : INotifyPropertyChanged
    {
        private bool _isActive;
        private ImageSource? _iconImage;

        public string Tag { get; init; } = string.Empty;
        public string Label { get; init; } = string.Empty;
        public string? AccentHex { get; init; }
        public string[] IconCandidates { get; init; } = Array.Empty<string>();

        public bool IsActive
        {
            get => _isActive;
            set { if (_isActive != value) { _isActive = value; OnPropertyChanged(); } }
        }

        public ImageSource? IconImage
        {
            get => _iconImage;
            set { if (!ReferenceEquals(_iconImage, value)) { _iconImage = value; OnPropertyChanged(); OnPropertyChanged(nameof(IconVisibility)); } }
        }
        public Visibility IconVisibility => _iconImage != null ? Visibility.Visible : Visibility.Collapsed;

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public sealed class BiosPillItem : INotifyPropertyChanged
    {
        private bool _isReady;
        private string _statusDetail = string.Empty;

        public string BiosKey { get; init; } = string.Empty;
        public string ShortName { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string RequirementHint { get; init; } = string.Empty;
        public bool IsOptional { get; init; }

        public bool IsReady
        {
            get => _isReady;
            set { _isReady = value; NotifyAll(); }
        }

        public string StatusDetail
        {
            get => _statusDetail;
            set { _statusDetail = value; NotifyAll(); }
        }

        public string PillText => IsReady ? $"{ShortName} ✓" : (IsOptional ? $"{ShortName} (Opt)" : $"{ShortName} !");
        public Brush PillForeground => SystemCatalog.CreateBrush(IsReady ? "#30D158" : (IsOptional ? "#8E8E98" : "#FFD452"));
        public Brush PillBorder => SystemCatalog.CreateBrush(IsReady ? "#4030D158" : (IsOptional ? "#28FFFFFF" : "#48FF9F0A"));
        public Brush PillBackground => SystemCatalog.CreateBrush(IsReady ? "#1630D158" : (IsOptional ? "#15151C" : "#18FF9F0A"));
        public string ToolTipText => $"{Title}\n{(string.IsNullOrEmpty(StatusDetail) ? RequirementHint : StatusDetail)}\nClick to import • Right-click to delete";

        private void NotifyAll()
        {
            OnPropertyChanged(nameof(IsReady)); OnPropertyChanged(nameof(StatusDetail));
            OnPropertyChanged(nameof(PillText)); OnPropertyChanged(nameof(PillForeground));
            OnPropertyChanged(nameof(PillBorder)); OnPropertyChanged(nameof(PillBackground));
            OnPropertyChanged(nameof(ToolTipText));
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public sealed record PlatformPreset(string Platform, string CoreName, string CoreId, string AccentHex, string ThumbnailFolder);

    public static class SystemCatalog
    {
        private const string IconBaseUrl = "https://raw.githubusercontent.com/libretro/retroarch-assets/master/xmb/systematic/png/";

        public static readonly HashSet<string> SupportedRomExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".nes", ".fds", ".sfc", ".smc", ".gba", ".gb", ".gbc", ".nds",
            ".z64", ".n64", ".v64", ".gcm", ".gcz", ".rvz", ".wbfs", ".3ds", ".cci", ".cxi", ".cia",
            ".vb", ".vboy", ".min",
            ".md", ".gen", ".smd", ".sms", ".gg", ".sg", ".32x", ".gdi", ".cdi",
            ".chd", ".pbp", ".cue", ".iso", ".cso", ".ccd",
            ".xiso", ".xex", ".zar",
            ".dosz", ".wad",
            ".pce", ".a26", ".a52", ".a78", ".lnx", ".j64", ".jag",
            ".ngp", ".ngc", ".ws", ".wsc",
            ".d64", ".t64", ".prg", ".crt", ".tap", ".adf", ".lha", ".hdf", ".adz", ".dms",
            ".jar", ".swf", ".sis", ".sisx", ".n-gage", ".apk", ".xapk"
        };

        public static readonly HashSet<string> ExtractableConsoleExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".nes", ".fds", ".sfc", ".smc", ".gba", ".gb", ".gbc", ".nds",
            ".z64", ".n64", ".v64", ".vb", ".vboy", ".min",
            ".md", ".gen", ".smd", ".sms", ".gg", ".sg", ".32x",
            ".pce", ".a26", ".a52", ".a78", ".lnx", ".j64", ".jag",
            ".ngp", ".ngc", ".ws", ".wsc",
            ".d64", ".t64", ".prg", ".crt", ".tap", ".adf", ".dms", ".wad", ".swf"
        };

        private static readonly HashSet<string> IgnoredZipMetaExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".txt", ".nfo", ".md", ".diz", ".url", ".ini", ".cfg", ".log",
            ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".ico", ".pdf",
            ".htm", ".html", ".xml", ".json", ".sfv", ".md5", ".sha1", ".sha256"
        };

        public static readonly Dictionary<string, PlatformPreset> Platforms = new(StringComparer.OrdinalIgnoreCase)
        {
            ["NES"] = new("NES", "FCEUmm", "fceumm_libretro.dll", "#FF453A", "Nintendo - Nintendo Entertainment System"),
            ["FDS"] = new("FDS", "FCEUmm", "fceumm_libretro.dll", "#FF6961", "Nintendo - Family Computer Disk System"),
            ["SNES"] = new("SNES", "Snes9x", "snes9x_libretro.dll", "#BF5AF2", "Nintendo - Super Nintendo Entertainment System"),
            ["GBA"] = new("GBA", "mGBA", "mgba_libretro.dll", "#7D7AFF", "Nintendo - Game Boy Advance"),
            ["GBC"] = new("GBC", "mGBA", "mgba_libretro.dll", "#30D158", "Nintendo - Game Boy Color"),
            ["GB"] = new("GB", "mGBA", "mgba_libretro.dll", "#64D2FF", "Nintendo - Game Boy"),
            ["NDS"] = new("NDS", "melonDS", "melonds_libretro.dll", "#5AC8FA", "Nintendo - Nintendo DS"),
            ["N64"] = new("N64", "RMG", "rmg_standalone", "#FF9F0A", "Nintendo - Nintendo 64"),
            ["GameCube"] = new("GameCube", "Dolphin", "dolphin_standalone", "#7D7AFF", "Nintendo - GameCube"),
            ["Wii"] = new("Wii", "Dolphin", "dolphin_standalone", "#64D2FF", "Nintendo - Wii"),
            ["3DS"] = new("3DS", "Azahar", "azahar_standalone", "#FF453A", "Nintendo - Nintendo 3DS"),
            ["Virtual Boy"] = new("Virtual Boy", "Beetle VB", "mednafen_vb_libretro.dll", "#FF375F", "Nintendo - Virtual Boy"),
            ["Pokemon Mini"] = new("Pokemon Mini", "PokeMini", "pokemini_libretro.dll", "#FFD452", "Nintendo - Pokemon Mini"),
            ["PS1"] = new("PS1", "PCSX ReARMed", "pcsx_rearmed_libretro.dll", "#0A84FF", "Sony - PlayStation"),
            ["PS2"] = new("PS2", "PCSX2", "pcsx2_standalone", "#5E5CE6", "Sony - PlayStation 2"),
            ["PSP"] = new("PSP", "PPSSPP", "ppsspp_standalone", "#64D2FF", "Sony - PlayStation Portable"),
            ["Genesis"] = new("Genesis", "Genesis Plus GX", "genesis_plus_gx_libretro.dll", "#FF9F0A", "Sega - Mega Drive - Genesis"),
            ["SMS"] = new("SMS", "Genesis Plus GX", "genesis_plus_gx_libretro.dll", "#FF9F0A", "Sega - Master System - Mark III"),
            ["GG"] = new("GG", "Genesis Plus GX", "genesis_plus_gx_libretro.dll", "#FF9F0A", "Sega - Game Gear"),
            ["SG-1000"] = new("SG-1000", "Genesis Plus GX", "genesis_plus_gx_libretro.dll", "#FF9F0A", "Sega - SG-1000"),
            ["Sega CD"] = new("Sega CD", "Genesis Plus GX", "genesis_plus_gx_libretro.dll", "#FF9F0A", "Sega - Mega-CD - Sega CD"),
            ["32X"] = new("32X", "PicoDrive", "picodrive_libretro.dll", "#FF9F0A", "Sega - 32X"),
            ["Saturn"] = new("Saturn", "Beetle Saturn", "mednafen_saturn_libretro.dll", "#5AC8FA", "Sega - Saturn"),
            ["Dreamcast"] = new("Dreamcast", "Flycast", "flycast_standalone", "#FF6B35", "Sega - Dreamcast"),
            ["Xbox"] = new("Xbox", "xemu", "xemu_standalone", "#30D158", "Microsoft - Xbox"),
            ["Xbox 360"] = new("Xbox 360", "Xenia Canary", "xenia_standalone", "#30D158", "Microsoft - Xbox 360"),
            ["Arcade"] = new("Arcade", "FinalBurn Neo", "fbneo_libretro.dll", "#FFD452", "FBNeo - Arcade Games"),
            ["MS-DOS"] = new("MS-DOS", "DOSBox-Pure", "dosbox_pure_libretro.dll", "#30D158", "DOS"),
            ["DOOM"] = new("DOOM", "PrBoom", "prboom_libretro.dll", "#FF453A", "DOOM"),
            ["PCE"] = new("PCE", "Beetle PCE Fast", "mednafen_pce_fast_libretro.dll", "#FF375F", "NEC - PC Engine - TurboGrafx 16"),
            ["A2600"] = new("A2600", "Stella", "stella_libretro.dll", "#FF6B35", "Atari - 2600"),
            ["A5200"] = new("A5200", "Atari800", "atari800_libretro.dll", "#FF6B35", "Atari - 5200"),
            ["A7800"] = new("A7800", "ProSystem", "prosystem_libretro.dll", "#FF6B35", "Atari - 7800"),
            ["Lynx"] = new("Lynx", "Handy", "handy_libretro.dll", "#FF9F0A", "Atari - Lynx"),
            ["Jaguar"] = new("Jaguar", "Virtual Jaguar", "virtualjaguar_libretro.dll", "#FF453A", "Atari - Jaguar"),
            ["NGP"] = new("NGP", "Beetle NeoPop", "mednafen_ngp_libretro.dll", "#30D158", "SNK - Neo Geo Pocket"),
            ["NGC"] = new("NGC", "Beetle NeoPop", "mednafen_ngp_libretro.dll", "#30D158", "SNK - Neo Geo Pocket Color"),
            ["WS"] = new("WS", "Beetle WonderSwan", "mednafen_wswan_libretro.dll", "#64D2FF", "Bandai - WonderSwan"),
            ["WSC"] = new("WSC", "Beetle WonderSwan", "mednafen_wswan_libretro.dll", "#64D2FF", "Bandai - WonderSwan Color"),
            ["C64"] = new("C64", "VICE x64", "vice_x64_libretro.dll", "#8E8E98", "Commodore - 64"),
            ["Amiga"] = new("Amiga", "PUAE", "puae_libretro.dll", "#FF9F0A", "Commodore - Amiga"),
            ["J2ME"] = new("J2ME", "FreeJ2ME-Plus", "freej2me_plus_libretro.dll", "#FF9F0A", "Mobile - J2ME"),
            ["Flash"] = new("Flash", "Ruffle", "ruffle_standalone", "#FF453A", "Adobe - Flash"),
            ["Symbian"] = new("Symbian", "EKA2L1", "eka2l1_standalone", "#64D2FF", "Nokia - N-Gage"),
            ["Android"] = new("Android", "Android 11", "android_standalone", "#3DDC84", "Google - Android")
        };

        public static readonly string[] ChangeTypeOrder =
        {
            "PS1", "PS2", "PSP", "Xbox", "Xbox 360",
            "GameCube", "Wii", "N64", "3DS", "NDS",
            "Sega CD", "Saturn", "Dreamcast", "Genesis", "32X",
            "Arcade", "MS-DOS", "DOOM", "Amiga", "C64",
            "NES", "FDS", "SNES", "GBA", "GBC", "GB",
            "J2ME", "Flash", "Symbian", "Android"
        };

        public static List<CoreCatalogItem> CreateCoreCatalog() => new()
        {
            new() { CoreId = "fceumm_libretro.dll", DisplayName = "NES / Famicom Disk", EngineLabel = "FCEUmm", PlatformsLabel = ".nes, .fds", ShortBadge = "NES", AccentHex = "#FF453A", Categories = new[] { "NES", "FDS" }, IconCandidates = new[] { "Nintendo - Nintendo Entertainment System", "Nintendo - Family Computer Disk System" } },
            new() { CoreId = "snes9x_libretro.dll", DisplayName = "Super Nintendo", EngineLabel = "Snes9x", PlatformsLabel = ".sfc, .smc", ShortBadge = "SNES", AccentHex = "#BF5AF2", Categories = new[] { "SNES" }, IconCandidates = new[] { "Nintendo - Super Nintendo Entertainment System" } },
            new() { CoreId = "mgba_libretro.dll", DisplayName = "Game Boy / GBC / GBA", EngineLabel = "mGBA", PlatformsLabel = ".gba, .gbc, .gb", ShortBadge = "GBA", AccentHex = "#7D7AFF", Categories = new[] { "GBA", "GBC", "GB" }, IconCandidates = new[] { "Nintendo - Game Boy Advance", "Nintendo - Game Boy Color", "Nintendo - Game Boy" } },
            new() { CoreId = "melonds_libretro.dll", DisplayName = "Nintendo DS", EngineLabel = "melonDS", PlatformsLabel = ".nds", ShortBadge = "NDS", AccentHex = "#5AC8FA", Categories = new[] { "NDS" }, IconCandidates = new[] { "Nintendo - Nintendo DS" } },
            new() { CoreId = "rmg_standalone", DisplayName = "Nintendo 64", EngineLabel = "RMG • GPU", PlatformsLabel = ".z64, .n64, .v64", ShortBadge = "N64", AccentHex = "#FF9F0A", Kind = CoreEngineKind.Standalone, Categories = new[] { "N64" }, IconCandidates = new[] { "Nintendo - Nintendo 64" } },
            new() { CoreId = "dolphin_standalone", DisplayName = "GameCube & Wii", EngineLabel = "Dolphin • GPU", PlatformsLabel = ".rvz, .iso, .gcm, .wbfs", ShortBadge = "GC/Wii", AccentHex = "#7D7AFF", Kind = CoreEngineKind.Standalone, Categories = new[] { "GameCube", "Wii" }, IconCandidates = new[] { "Nintendo - GameCube", "Nintendo - Wii" } },
            new() { CoreId = "azahar_standalone", DisplayName = "Nintendo 3DS", EngineLabel = "Azahar • GPU", PlatformsLabel = ".3ds, .cci, .cxi", ShortBadge = "3DS", AccentHex = "#FF453A", Kind = CoreEngineKind.Standalone, Categories = new[] { "3DS" }, IconCandidates = new[] { "Nintendo - Nintendo 3DS" } },
            new() { CoreId = "mednafen_vb_libretro.dll", DisplayName = "Virtual Boy", EngineLabel = "Beetle VB", PlatformsLabel = ".vb, .vboy", ShortBadge = "VB", AccentHex = "#FF375F", Categories = new[] { "Virtual Boy" }, IconCandidates = new[] { "Nintendo - Virtual Boy" } },
            new() { CoreId = "pokemini_libretro.dll", DisplayName = "Pokémon Mini", EngineLabel = "PokeMini", PlatformsLabel = ".min", ShortBadge = "MINI", AccentHex = "#FFD452", Categories = new[] { "Pokemon Mini" }, IconCandidates = new[] { "Nintendo - Pokemon Mini" } },
            new() { CoreId = "pcsx_rearmed_libretro.dll", DisplayName = "PlayStation 1", EngineLabel = "PCSX ReARMed", PlatformsLabel = ".chd, .pbp, .cue, .iso", ShortBadge = "PS1", AccentHex = "#0A84FF", Categories = new[] { "PS1" }, IconCandidates = new[] { "Sony - PlayStation" } },
            new() { CoreId = "pcsx2_standalone", DisplayName = "PlayStation 2", EngineLabel = "PCSX2 • GPU + BIOS", PlatformsLabel = ".iso, .chd, .cso", ShortBadge = "PS2", AccentHex = "#5E5CE6", Kind = CoreEngineKind.Standalone, Categories = new[] { "PS2" }, IconCandidates = new[] { "Sony - PlayStation 2" } },
            new() { CoreId = "ppsspp_standalone", DisplayName = "PlayStation Portable", EngineLabel = "PPSSPP • GPU", PlatformsLabel = ".iso, .cso, .pbp", ShortBadge = "PSP", AccentHex = "#64D2FF", Kind = CoreEngineKind.Standalone, Categories = new[] { "PSP" }, IconCandidates = new[] { "Sony - PlayStation Portable" } },
            new() { CoreId = "genesis_plus_gx_libretro.dll", DisplayName = "Sega Genesis / CD / SMS", EngineLabel = "Genesis Plus GX", PlatformsLabel = ".md, .sms, .gg, .sg, .chd", ShortBadge = "SEGA", AccentHex = "#FF9F0A", Categories = new[] { "Sega" }, IconCandidates = new[] { "Sega - Mega Drive - Genesis", "Sega - Master System - Mark III" } },
            new() { CoreId = "picodrive_libretro.dll", DisplayName = "Sega Genesis 32X", EngineLabel = "PicoDrive", PlatformsLabel = ".32x, .md", ShortBadge = "32X", AccentHex = "#FF9F0A", Categories = new[] { "Sega" }, IconCandidates = new[] { "Sega - 32X" } },
            new() { CoreId = "mednafen_saturn_libretro.dll", DisplayName = "Sega Saturn", EngineLabel = "Beetle Saturn • BIOS", PlatformsLabel = ".chd, .cue, .ccd", ShortBadge = "SAT", AccentHex = "#5AC8FA", Categories = new[] { "Saturn" }, IconCandidates = new[] { "Sega - Saturn" } },
            new() { CoreId = "flycast_standalone", DisplayName = "Sega Dreamcast", EngineLabel = "Flycast • GPU", PlatformsLabel = ".chd, .gdi, .cdi", ShortBadge = "DC", AccentHex = "#FF6B35", Kind = CoreEngineKind.Standalone, Categories = new[] { "Dreamcast" }, IconCandidates = new[] { "Sega - Dreamcast" } },
            new() { CoreId = "xemu_standalone", DisplayName = "Original Xbox", EngineLabel = "xemu • GPU + BIOS", PlatformsLabel = ".xiso, .iso", ShortBadge = "XBOX", AccentHex = "#30D158", Kind = CoreEngineKind.Standalone, Categories = new[] { "Xbox" }, IconCandidates = new[] { "Microsoft - Xbox" } },
            new() { CoreId = "xenia_standalone", DisplayName = "Xbox 360", EngineLabel = "Xenia Canary • GPU", PlatformsLabel = ".iso, .xex, .zar", ShortBadge = "X360", AccentHex = "#30D158", Kind = CoreEngineKind.Standalone, Categories = new[] { "Xbox 360" }, IconCandidates = new[] { "Microsoft - Xbox 360", "Microsoft - Xbox" } },
            new() { CoreId = "fbneo_libretro.dll", DisplayName = "Arcade", EngineLabel = "FinalBurn Neo", PlatformsLabel = ".zip (Arcade ROMset)", ShortBadge = "ARC", AccentHex = "#FFD452", Categories = new[] { "Arcade" }, IconCandidates = new[] { "FBNeo - Arcade Games", "MAME" } },
            new() { CoreId = "dosbox_pure_libretro.dll", DisplayName = "MS-DOS", EngineLabel = "DOSBox-Pure", PlatformsLabel = ".zip, .dosz, .exe", ShortBadge = "DOS", AccentHex = "#30D158", Categories = new[] { "MS-DOS" }, IconCandidates = new[] { "DOS" } },
            new() { CoreId = "prboom_libretro.dll", DisplayName = "DOOM", EngineLabel = "PrBoom", PlatformsLabel = ".wad", ShortBadge = "DOOM", AccentHex = "#FF453A", Categories = new[] { "DOOM" }, IconCandidates = new[] { "DOOM" } },
            new() { CoreId = "mednafen_pce_fast_libretro.dll", DisplayName = "PC Engine / TG-16", EngineLabel = "Beetle PCE Fast", PlatformsLabel = ".pce", ShortBadge = "PCE", AccentHex = "#FF375F", Categories = new[] { "PCE" }, IconCandidates = new[] { "NEC - PC Engine - TurboGrafx 16" } },
            new() { CoreId = "stella_libretro.dll", DisplayName = "Atari 2600", EngineLabel = "Stella", PlatformsLabel = ".a26", ShortBadge = "2600", AccentHex = "#FF6B35", Categories = new[] { "Atari" }, IconCandidates = new[] { "Atari - 2600" } },
            new() { CoreId = "atari800_libretro.dll", DisplayName = "Atari 5200", EngineLabel = "Atari800 • BIOS", PlatformsLabel = ".a52", ShortBadge = "5200", AccentHex = "#FF6B35", Categories = new[] { "Atari" }, IconCandidates = new[] { "Atari - 5200" } },
            new() { CoreId = "prosystem_libretro.dll", DisplayName = "Atari 7800", EngineLabel = "ProSystem", PlatformsLabel = ".a78", ShortBadge = "7800", AccentHex = "#FF6B35", Categories = new[] { "Atari" }, IconCandidates = new[] { "Atari - 7800" } },
            new() { CoreId = "handy_libretro.dll", DisplayName = "Atari Lynx", EngineLabel = "Handy", PlatformsLabel = ".lnx", ShortBadge = "LYNX", AccentHex = "#FF9F0A", Categories = new[] { "Atari" }, IconCandidates = new[] { "Atari - Lynx" } },
            new() { CoreId = "virtualjaguar_libretro.dll", DisplayName = "Atari Jaguar", EngineLabel = "Virtual Jaguar", PlatformsLabel = ".j64, .jag", ShortBadge = "JAG", AccentHex = "#FF453A", Categories = new[] { "Atari" }, IconCandidates = new[] { "Atari - Jaguar" } },
            new() { CoreId = "mednafen_ngp_libretro.dll", DisplayName = "Neo Geo Pocket", EngineLabel = "Beetle NeoPop", PlatformsLabel = ".ngp, .ngc", ShortBadge = "NGP", AccentHex = "#30D158", Categories = new[] { "NGP" }, IconCandidates = new[] { "SNK - Neo Geo Pocket Color", "SNK - Neo Geo Pocket" } },
            new() { CoreId = "mednafen_wswan_libretro.dll", DisplayName = "WonderSwan / Color", EngineLabel = "Beetle WonderSwan", PlatformsLabel = ".ws, .wsc", ShortBadge = "WS", AccentHex = "#64D2FF", Categories = new[] { "WS" }, IconCandidates = new[] { "Bandai - WonderSwan Color", "Bandai - WonderSwan" } },
            new() { CoreId = "vice_x64_libretro.dll", DisplayName = "Commodore 64", EngineLabel = "VICE x64", PlatformsLabel = ".d64, .t64, .prg, .crt", ShortBadge = "C64", AccentHex = "#8E8E98", Categories = new[] { "C64" }, IconCandidates = new[] { "Commodore - 64" } },
            new() { CoreId = "puae_libretro.dll", DisplayName = "Commodore Amiga", EngineLabel = "PUAE", PlatformsLabel = ".adf, .lha, .hdf", ShortBadge = "AMIGA", AccentHex = "#FF9F0A", Categories = new[] { "Amiga" }, IconCandidates = new[] { "Commodore - Amiga" } },
            new() { CoreId = "freej2me_plus_libretro.dll", DisplayName = "Java ME (J2ME)", EngineLabel = "FreeJ2ME-Plus • Win7", PlatformsLabel = ".jar", ShortBadge = "J2ME", AccentHex = "#FF9F0A", Kind = CoreEngineKind.J2me, Categories = new[] { "J2ME" }, IconCandidates = new[] { "Mobile - J2ME", "Java" } },
            new() { CoreId = "ruffle_standalone", DisplayName = "Adobe Flash", EngineLabel = "Ruffle • GPU", PlatformsLabel = ".swf", ShortBadge = "SWF", AccentHex = "#FF453A", Kind = CoreEngineKind.Standalone, Categories = new[] { "Flash" }, IconCandidates = new[] { "Adobe - Flash", "Flash" } },
            new() { CoreId = "eka2l1_standalone", DisplayName = "Symbian OS / N-Gage", EngineLabel = "EKA2L1 • GPU", PlatformsLabel = ".sis, .sisx, .n-gage", ShortBadge = "S60", AccentHex = "#64D2FF", Kind = CoreEngineKind.Standalone, Categories = new[] { "Symbian" }, IconCandidates = new[] { "Nokia - N-Gage", "Mobile - Symbian" } },
            new() { CoreId = "android_standalone", DisplayName = "Android (Offline Games)", EngineLabel = "Android 11 • GPU", PlatformsLabel = ".apk, .xapk", ShortBadge = "APK", AccentHex = "#3DDC84", Kind = CoreEngineKind.Standalone, Categories = new[] { "Android" }, IconCandidates = new[] { "Google - Android", "Android" } }
        };

        public static List<DrawerCategoryItem> CreateAllDrawerCategories() => new()
        {
            new() { Tag = "All", Label = "All Games" },
            new() { Tag = "Favorites", Label = "★ Favorites", AccentHex = "#FFD452" },
            new() { Tag = "NES", Label = "NES", IconCandidates = new[] { "Nintendo - Nintendo Entertainment System" } },
            new() { Tag = "FDS", Label = "Famicom Disk", IconCandidates = new[] { "Nintendo - Family Computer Disk System" } },
            new() { Tag = "SNES", Label = "SNES", IconCandidates = new[] { "Nintendo - Super Nintendo Entertainment System" } },
            new() { Tag = "GBA", Label = "GBA", IconCandidates = new[] { "Nintendo - Game Boy Advance" } },
            new() { Tag = "GBC", Label = "GBC", IconCandidates = new[] { "Nintendo - Game Boy Color" } },
            new() { Tag = "GB", Label = "Game Boy", IconCandidates = new[] { "Nintendo - Game Boy" } },
            new() { Tag = "NDS", Label = "Nintendo DS", IconCandidates = new[] { "Nintendo - Nintendo DS" } },
            new() { Tag = "N64", Label = "Nintendo 64", IconCandidates = new[] { "Nintendo - Nintendo 64" } },
            new() { Tag = "GameCube", Label = "GameCube", IconCandidates = new[] { "Nintendo - GameCube" } },
            new() { Tag = "Wii", Label = "Nintendo Wii", IconCandidates = new[] { "Nintendo - Wii" } },
            new() { Tag = "3DS", Label = "Nintendo 3DS", IconCandidates = new[] { "Nintendo - Nintendo 3DS" } },
            new() { Tag = "Virtual Boy", Label = "Virtual Boy", IconCandidates = new[] { "Nintendo - Virtual Boy" } },
            new() { Tag = "Pokemon Mini", Label = "Pokémon Mini", IconCandidates = new[] { "Nintendo - Pokemon Mini" } },
            new() { Tag = "PS1", Label = "PS1", IconCandidates = new[] { "Sony - PlayStation" } },
            new() { Tag = "PS2", Label = "PS2", IconCandidates = new[] { "Sony - PlayStation 2" } },
            new() { Tag = "PSP", Label = "PSP", IconCandidates = new[] { "Sony - PlayStation Portable" } },
            new() { Tag = "Sega", Label = "Sega / CD / 32X", IconCandidates = new[] { "Sega - Mega Drive - Genesis" } },
            new() { Tag = "Saturn", Label = "Sega Saturn", IconCandidates = new[] { "Sega - Saturn" } },
            new() { Tag = "Dreamcast", Label = "Dreamcast", IconCandidates = new[] { "Sega - Dreamcast" } },
            new() { Tag = "Xbox", Label = "Xbox", IconCandidates = new[] { "Microsoft - Xbox" } },
            new() { Tag = "Xbox 360", Label = "Xbox 360", IconCandidates = new[] { "Microsoft - Xbox 360", "Microsoft - Xbox" } },
            new() { Tag = "Arcade", Label = "Arcade", IconCandidates = new[] { "FBNeo - Arcade Games", "MAME" } },
            new() { Tag = "MS-DOS", Label = "MS-DOS", IconCandidates = new[] { "DOS" } },
            new() { Tag = "DOOM", Label = "DOOM", IconCandidates = new[] { "DOOM" } },
            new() { Tag = "PCE", Label = "PC Engine", IconCandidates = new[] { "NEC - PC Engine - TurboGrafx 16" } },
            new() { Tag = "Atari", Label = "Atari", IconCandidates = new[] { "Atari - 2600" } },
            new() { Tag = "NGP", Label = "Neo Geo Pocket", IconCandidates = new[] { "SNK - Neo Geo Pocket Color" } },
            new() { Tag = "WS", Label = "WonderSwan", IconCandidates = new[] { "Bandai - WonderSwan Color" } },
            new() { Tag = "C64", Label = "Commodore 64", IconCandidates = new[] { "Commodore - 64" } },
            new() { Tag = "Amiga", Label = "Amiga", IconCandidates = new[] { "Commodore - Amiga" } },
            new() { Tag = "J2ME", Label = "Java ME", IconCandidates = new[] { "Mobile - J2ME" } },
            new() { Tag = "Flash", Label = "Adobe Flash", IconCandidates = new[] { "Adobe - Flash" } },
            new() { Tag = "Symbian", Label = "Symbian OS", IconCandidates = new[] { "Nokia - N-Gage" } },
            new() { Tag = "Android", Label = "Android", IconCandidates = new[] { "Google - Android", "Android" } }
        };

        public static List<BiosPillItem> CreateBiosPills() => new()
        {
            new() { BiosKey = "ps2", ShortName = "PS2", Title = "PlayStation 2 BIOS", RequirementHint = "PS2 BIOS (.bin / .rom0) with ROMDIR table" },
            new() { BiosKey = "xbox", ShortName = "Xbox", Title = "Original Xbox (xemu) Files", RequirementHint = "MCPX Boot ROM (512B) + Flash BIOS (.bin) + HDD (.qcow2)" },
            new() { BiosKey = "saturn", ShortName = "Saturn", Title = "Sega Saturn BIOS", RequirementHint = "512 KB Saturn BIOS (sega_101.bin / mpr-17933.bin)" },
            new() { BiosKey = "segacd", ShortName = "Sega CD", Title = "Sega CD BIOS", RequirementHint = "128 KB Sega CD BIOS (bios_CD_U/E/J.bin)" },
            new() { BiosKey = "fds", ShortName = "FDS", Title = "Famicom Disk System BIOS", RequirementHint = "8 KB disksys.rom" },
            new() { BiosKey = "atari5200", ShortName = "Atari 5200", Title = "Atari 5200 BIOS", RequirementHint = "2 KB 5200.rom" },
            new() { BiosKey = "amiga", ShortName = "Amiga", Title = "Commodore Amiga Kickstart (Optional)", RequirementHint = "256KB/512KB Kickstart ROM (built-in AROS works too)", IsOptional = true },
            new() { BiosKey = "symbian", ShortName = "Symbian", Title = "Symbian OS / N-Gage Firmware", RequirementHint = "Phone ROM (>=1MB .rom) / .rpkg / .fpsx firmware for EKA2L1" }
        };

        // ================= ORIGINAL CONSOLE ICON CACHE & LOADER =================

        private static readonly Dictionary<string, BitmapImage?> _iconMemCache = new(StringComparer.OrdinalIgnoreCase);

        public static async Task<BitmapImage?> LoadSystemIconAsync(HttpClient http, string iconsDir, string[] candidates, int decodePx = 128)
        {
            if (candidates == null || candidates.Length == 0) return null;
            Directory.CreateDirectory(iconsDir);

            foreach (string rawName in candidates)
            {
                if (string.IsNullOrWhiteSpace(rawName)) continue;
                string cacheKey = $"{rawName}_{decodePx}";
                if (_iconMemCache.TryGetValue(cacheKey, out var cached) && cached != null) return cached;

                string safeFile = string.Concat(rawName.Split(Path.GetInvalidFileNameChars())) + ".png";
                string localPath = Path.Combine(iconsDir, safeFile);

                if (File.Exists(localPath))
                {
                    var bmp = await Task.Run(() => LoadFrozenPng(localPath, decodePx));
                    if (bmp != null) { _iconMemCache[cacheKey] = bmp; return bmp; }
                }

                try
                {
                    string url = IconBaseUrl + Uri.EscapeDataString(rawName + ".png");
                    using var resp = await http.GetAsync(url);
                    if (!resp.IsSuccessStatusCode) continue;
                    byte[] bytes = await resp.Content.ReadAsByteArrayAsync();
                    if (bytes.Length < 128) continue;
                    await File.WriteAllBytesAsync(localPath, bytes);
                    var bmp = await Task.Run(() => LoadFrozenPngBytes(bytes, decodePx));
                    if (bmp != null) { _iconMemCache[cacheKey] = bmp; return bmp; }
                }
                catch { }
            }
            return null;
        }

        private static BitmapImage? LoadFrozenPng(string path, int decodePx)
        {
            try { return LoadFrozenPngBytes(File.ReadAllBytes(path), decodePx); }
            catch { return null; }
        }

        private static BitmapImage? LoadFrozenPngBytes(byte[] bytes, int decodePx)
        {
            try
            {
                using var ms = new MemoryStream(bytes);
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.DecodePixelWidth = decodePx;
                bmp.StreamSource = ms;
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch { return null; }
        }

        public static SolidColorBrush CreateBrush(string hex)
        {
            try { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); b.Freeze(); return b; }
            catch { var fb = new SolidColorBrush(Colors.IndianRed); fb.Freeze(); return fb; }
        }

        // ================= STRUCTURAL BIOS VALIDATORS (STRICT FORMAT, ZERO SOURCE LOCK) =================

        public static bool IsIgnoredZipMetadata(string entryFullName, string entryName)
        {
            if (string.IsNullOrWhiteSpace(entryName)) return true;
            if (entryFullName.Contains("__MACOSX/", StringComparison.OrdinalIgnoreCase) ||
                entryFullName.Contains("__MACOSX\\", StringComparison.OrdinalIgnoreCase)) return true;
            if (entryName.StartsWith("._", StringComparison.Ordinal) ||
                entryName.Equals(".DS_Store", StringComparison.OrdinalIgnoreCase) ||
                entryName.Equals("Thumbs.db", StringComparison.OrdinalIgnoreCase) ||
                entryName.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase)) return true;
            return IgnoredZipMetaExtensions.Contains(Path.GetExtension(entryName));
        }

        public static bool HasNonBinaryMagic(ReadOnlySpan<byte> buf)
        {
            if (buf.Length < 4) return false;
            if (buf[0] == 0x50 && buf[1] == 0x4B && (buf[2] == 0x03 || buf[2] == 0x05 || buf[2] == 0x07)) return true; // ZIP
            if (buf[0] == 0x89 && buf[1] == 0x50 && buf[2] == 0x4E && buf[3] == 0x47) return true; // PNG
            if (buf[0] == 0xFF && buf[1] == 0xD8 && buf[2] == 0xFF) return true; // JPEG
            if (buf[0] == 0x25 && buf[1] == 0x50 && buf[2] == 0x44 && buf[3] == 0x46) return true; // PDF
            if (buf[0] == 0x47 && buf[1] == 0x49 && buf[2] == 0x46 && buf[3] == 0x38) return true; // GIF
            if (buf[0] == 0x4D && buf[1] == 0x5A) return true; // PE/EXE
            if (buf[0] == 0x52 && buf[1] == 0x61 && buf[2] == 0x72 && buf[3] == 0x21) return true; // RAR
            if (buf[0] == 0x37 && buf[1] == 0x7A && buf[2] == 0xBC && buf[3] == 0xAF) return true; // 7z
            if (buf[0] == 0x4E && buf[1] == 0x45 && buf[2] == 0x53 && buf[3] == 0x1A) return true; // iNES ROM
            return false;
        }

        private static bool IsMostlyAsciiText(ReadOnlySpan<byte> buf)
        {
            if (buf.Length == 0) return true;
            int printable = 0;
            for (int i = 0; i < buf.Length; i++)
            {
                byte b = buf[i];
                if ((b >= 0x20 && b <= 0x7E) || b == 0x09 || b == 0x0A || b == 0x0D) printable++;
            }
            return printable > (buf.Length * 85) / 100;
        }

        private static bool IsAllByte(ReadOnlySpan<byte> buf, byte value)
        {
            for (int i = 0; i < buf.Length; i++) if (buf[i] != value) return false;
            return true;
        }

        private static int CountDistinctBytes(ReadOnlySpan<byte> buf)
        {
            Span<bool> seen = stackalloc bool[256];
            int count = 0;
            for (int i = 0; i < buf.Length; i++) if (!seen[buf[i]]) { seen[buf[i]] = true; count++; }
            return count;
        }

        private static bool ContainsAscii(ReadOnlySpan<byte> buf, string text) =>
            buf.IndexOf(Encoding.ASCII.GetBytes(text)) >= 0;

        public static bool IsValidPs2MainBios(string filePath)
        {
            try
            {
                var fi = new FileInfo(filePath);
                if (!fi.Exists || fi.Length < 256 * 1024 || fi.Length > 16 * 1024 * 1024) return false;
                string ext = Path.GetExtension(filePath);
                if (!ext.Equals(".bin", StringComparison.OrdinalIgnoreCase) && !ext.Equals(".rom", StringComparison.OrdinalIgnoreCase) && !ext.Equals(".rom0", StringComparison.OrdinalIgnoreCase)) return false;

                using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                byte[] buf = new byte[65536];
                int readLen = fs.Read(buf, 0, buf.Length);
                if (readLen < 512 || HasNonBinaryMagic(buf.AsSpan(0, readLen)) || IsMostlyAsciiText(buf.AsSpan(0, Math.Min(4096, readLen)))) return false;

                bool hasRomDir = ContainsAscii(buf.AsSpan(0, readLen), "ROMDIR");
                bool hasPs2Tag = ContainsAscii(buf.AsSpan(0, readLen), "RESET") ||
                                 ContainsAscii(buf.AsSpan(0, readLen), "ROMVER") ||
                                 ContainsAscii(buf.AsSpan(0, readLen), "OSDSYS") ||
                                 ContainsAscii(buf.AsSpan(0, readLen), "IOPBTCONF");
                if (hasRomDir && hasPs2Tag) return true;

                long scanned = readLen;
                while (scanned < 4 * 1024 * 1024)
                {
                    Buffer.BlockCopy(buf, readLen - 16, buf, 0, 16);
                    int n = fs.Read(buf, 16, buf.Length - 16);
                    if (n <= 0) break;
                    readLen = 16 + n;
                    scanned += n;
                    if (!hasRomDir && ContainsAscii(buf.AsSpan(0, readLen), "ROMDIR")) hasRomDir = true;
                    if (!hasPs2Tag && (ContainsAscii(buf.AsSpan(0, readLen), "RESET") ||
                                       ContainsAscii(buf.AsSpan(0, readLen), "ROMVER") ||
                                       ContainsAscii(buf.AsSpan(0, readLen), "OSDSYS"))) hasPs2Tag = true;
                    if (hasRomDir && hasPs2Tag) return true;
                }
            }
            catch { }
            return false;
        }

        public static bool IsValidPs2Companion(string filePath)
        {
            try
            {
                var fi = new FileInfo(filePath);
                string ext = Path.GetExtension(filePath).ToLowerInvariant();
                if (!fi.Exists || fi.Length < 16 || fi.Length > 16 * 1024 * 1024) return false;
                if (ext is not (".rom1" or ".rom2" or ".erom" or ".nvm" or ".mec")) return false;
                byte[] probe = new byte[(int)Math.Min(4096, fi.Length)];
                using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                int r = fs.Read(probe, 0, probe.Length);
                return r >= 16 && !HasNonBinaryMagic(probe.AsSpan(0, r));
            }
            catch { return false; }
        }

        public static XboxSystemFileKind ClassifyXboxFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath)) return XboxSystemFileKind.Invalid;
            try
            {
                long len = new FileInfo(filePath).Length;
                string ext = Path.GetExtension(filePath);

                if (ext.Equals(".qcow2", StringComparison.OrdinalIgnoreCase) && len >= 65536)
                {
                    Span<byte> hdr = stackalloc byte[8];
                    using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    if (fs.Read(hdr) == 8 && hdr[0] == 0x51 && hdr[1] == 0x46 && hdr[2] == 0x49 && hdr[3] == 0xFB)
                    {
                        uint ver = ((uint)hdr[4] << 24) | ((uint)hdr[5] << 16) | ((uint)hdr[6] << 8) | hdr[7];
                        if (ver is 2 or 3) return XboxSystemFileKind.Hdd;
                    }
                    return XboxSystemFileKind.Invalid;
                }

                if (ext.Equals(".img", StringComparison.OrdinalIgnoreCase) && len >= 64L * 1024 * 1024)
                {
                    byte[] probe = new byte[4096];
                    using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    int r = fs.Read(probe, 0, probe.Length);
                    if (r >= 512 && !HasNonBinaryMagic(probe.AsSpan(0, r)) && !IsMostlyAsciiText(probe.AsSpan(0, r))) return XboxSystemFileKind.Hdd;
                    return XboxSystemFileKind.Invalid;
                }

                if (len == 512 && (ext.Equals(".bin", StringComparison.OrdinalIgnoreCase) || ext.Equals(".rom", StringComparison.OrdinalIgnoreCase)))
                {
                    byte[] data = File.ReadAllBytes(filePath);
                    if (!HasNonBinaryMagic(data) && !IsMostlyAsciiText(data) && CountDistinctBytes(data) >= 32)
                    {
                        var vec = data.AsSpan(496, 16);
                        if (!IsAllByte(vec, 0x00) && !IsAllByte(vec, 0xFF)) return XboxSystemFileKind.Mcpx;
                    }
                }

                if (len is (262144 or 524288 or 1048576) &&
                    (ext.Equals(".bin", StringComparison.OrdinalIgnoreCase) || ext.Equals(".rom", StringComparison.OrdinalIgnoreCase)) &&
                    !Path.GetFileName(filePath).Contains("eeprom", StringComparison.OrdinalIgnoreCase))
                {
                    // Never mistake other consoles' BIOS/ROMs for Xbox Flash BIOS
                    if (IsValidAmigaKickstart(filePath) || IsValidSaturnBios(filePath) || IsValidPs2MainBios(filePath) || IsValidSymbianFirmware(filePath))
                        return XboxSystemFileKind.Invalid;

                    using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    byte[] head = new byte[65536];
                    int r = fs.Read(head, 0, head.Length);
                    if (r >= 4096 && !HasNonBinaryMagic(head.AsSpan(0, r)) && !IsMostlyAsciiText(head.AsSpan(0, r)) && CountDistinctBytes(head.AsSpan(0, r)) >= 32)
                    {
                        if (head[0] == 0x51 && head[1] == 0x46 && head[2] == 0x49 && head[3] == 0xFB) return XboxSystemFileKind.Invalid;
                        if (ContainsAscii(head.AsSpan(0, r), "SEGA SATURN") || ContainsAscii(head.AsSpan(0, r), "SEGASATURN") || ContainsAscii(head.AsSpan(0, r), "SEGA MEGA DRIVE")) return XboxSystemFileKind.Invalid;
                        if (ContainsAscii(head.AsSpan(0, r), "ROMDIR")) return XboxSystemFileKind.Invalid;
                        Span<byte> tail = stackalloc byte[16];
                        fs.Seek(len - 16, SeekOrigin.Begin);
                        if (fs.Read(tail) == 16 && !IsAllByte(tail, 0x00) && !IsAllByte(tail, 0xFF)) return XboxSystemFileKind.FlashBios;
                    }
                }
            }
            catch { }
            return XboxSystemFileKind.Invalid;
        }

        public static bool IsValidSaturnBios(string filePath)
        {
            try
            {
                var fi = new FileInfo(filePath);
                if (!fi.Exists || fi.Length != 524288) return false;
                string ext = Path.GetExtension(filePath);
                if (!ext.Equals(".bin", StringComparison.OrdinalIgnoreCase) && !ext.Equals(".rom", StringComparison.OrdinalIgnoreCase)) return false;

                byte[] buf = new byte[8192];
                using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                int r = fs.Read(buf, 0, buf.Length);
                if (r < 2048 || HasNonBinaryMagic(buf.AsSpan(0, r)) || IsMostlyAsciiText(buf.AsSpan(0, r))) return false;
                if (ContainsAscii(buf.AsSpan(0, r), "MEGA DRIVE") || ContainsAscii(buf.AsSpan(0, r), "SEGA GENESIS")) return false;
                return ContainsAscii(buf.AsSpan(0, r), "SEGA SATURN") ||
                       ContainsAscii(buf.AsSpan(0, r), "SEGASATURN") ||
                       ContainsAscii(buf.AsSpan(0, r), "SEGA ENTERPRISES");
            }
            catch { return false; }
        }

        public static bool IsValidSegaCdBios(string filePath)
        {
            try
            {
                var fi = new FileInfo(filePath);
                if (!fi.Exists || fi.Length != 131072) return false;
                string ext = Path.GetExtension(filePath);
                if (!ext.Equals(".bin", StringComparison.OrdinalIgnoreCase) && !ext.Equals(".rom", StringComparison.OrdinalIgnoreCase)) return false;

                byte[] buf = new byte[2048];
                using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                int r = fs.Read(buf, 0, buf.Length);
                if (r < 512 || HasNonBinaryMagic(buf.AsSpan(0, r)) || IsMostlyAsciiText(buf.AsSpan(0, r))) return false;
                bool hasSega = ContainsAscii(buf.AsSpan(0, 1024), "SEGA");
                bool hasCdMarker = ContainsAscii(buf.AsSpan(0, r), "CD") ||
                                   ContainsAscii(buf.AsSpan(0, r), "BOOT") ||
                                   ContainsAscii(buf.AsSpan(0, r), "WONDER") ||
                                   ContainsAscii(buf.AsSpan(0, r), "MULTIMEGA") ||
                                   ContainsAscii(buf.AsSpan(0, r), "LASER");
                return hasSega && hasCdMarker;
            }
            catch { return false; }
        }

        public static bool IsValidFdsBios(string filePath)
        {
            try
            {
                var fi = new FileInfo(filePath);
                if (!fi.Exists || fi.Length != 8192) return false;
                string ext = Path.GetExtension(filePath);
                if (!ext.Equals(".rom", StringComparison.OrdinalIgnoreCase) && !ext.Equals(".bin", StringComparison.OrdinalIgnoreCase)) return false;

                byte[] data = File.ReadAllBytes(filePath);
                if (HasNonBinaryMagic(data) || IsMostlyAsciiText(data) || CountDistinctBytes(data) < 32) return false;

                // FDS BIOS maps to $E000-$FFFF in 6502 CPU space -> NMI/RESET/IRQ vectors must point to $E000-$FFFF
                return data[0x1FFB] >= 0xE0 && data[0x1FFD] >= 0xE0 && data[0x1FFF] >= 0xE0;
            }
            catch { return false; }
        }

        public static bool IsValidAtari5200Bios(string filePath)
        {
            try
            {
                var fi = new FileInfo(filePath);
                if (!fi.Exists || fi.Length != 2048) return false;
                string ext = Path.GetExtension(filePath);
                if (!ext.Equals(".rom", StringComparison.OrdinalIgnoreCase) && !ext.Equals(".bin", StringComparison.OrdinalIgnoreCase)) return false;

                byte[] data = File.ReadAllBytes(filePath);
                if (HasNonBinaryMagic(data) || IsMostlyAsciiText(data) || CountDistinctBytes(data) < 32) return false;

                // Atari 5200 BIOS maps to $F800-$FFFF -> 6502 RESET vector at $FFFC-$FFFD must point to $F800-$FFFF
                return data[0x07FD] >= 0xF8;
            }
            catch { return false; }
        }

        public static bool IsValidAmigaKickstart(string filePath)
        {
            try
            {
                var fi = new FileInfo(filePath);
                if (!fi.Exists || fi.Length is not (262144 or 524288)) return false;
                string ext = Path.GetExtension(filePath).ToLowerInvariant();
                string fn = Path.GetFileName(filePath);
                if (ext is not (".rom" or ".bin" or ".a500" or ".a600" or ".a1200" or ".a4000") &&
                    !fn.StartsWith("kick", StringComparison.OrdinalIgnoreCase)) return false;

                byte[] buf = new byte[4096];
                using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                int r = fs.Read(buf, 0, buf.Length);
                if (r < 512 || HasNonBinaryMagic(buf.AsSpan(0, r)) || IsMostlyAsciiText(buf.AsSpan(0, r))) return false;

                // Standard Amiga Kickstart ROM header bytes (0x1111 = 256KB, 0x1114 = 512KB, 0x1116 = extended) or Cloanto AMIROMTYPE1
                bool hasKickHeader = (buf[0] == 0x11 && (buf[1] == 0x11 || buf[1] == 0x14 || buf[1] == 0x16)) ||
                                     ContainsAscii(buf.AsSpan(0, 32), "AMIROMTYPE");
                bool hasAmigaString = ContainsAscii(buf.AsSpan(0, r), "Kickstart") ||
                                      ContainsAscii(buf.AsSpan(0, r), "Amiga") ||
                                      ContainsAscii(buf.AsSpan(0, r), "exec.library");
                return hasKickHeader || hasAmigaString;
            }
            catch { return false; }
        }

        public static bool IsValidSymbianFirmware(string filePath)
        {
            try
            {
                var fi = new FileInfo(filePath);
                string ext = Path.GetExtension(filePath).ToLowerInvariant();
                if (!fi.Exists) return false;

                if (ext == ".rpkg")
                {
                    if (fi.Length < 4096) return false;
                    Span<byte> hdr = stackalloc byte[4];
                    using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    return fs.Read(hdr) >= 3 && hdr[0] == 0x52 && hdr[1] == 0x50 && hdr[2] == 0x4B; // "RPK"
                }

                if (ext == ".vpl")
                {
                    if (fi.Length < 64 || fi.Length > 2 * 1024 * 1024) return false;
                    byte[] probe = new byte[(int)Math.Min(4096, fi.Length)];
                    using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    int r = fs.Read(probe, 0, probe.Length);
                    return r >= 32 && (ContainsAscii(probe.AsSpan(0, r), "Variant") || ContainsAscii(probe.AsSpan(0, r), "VPL"));
                }

                if (ext == ".fpsx")
                {
                    if (fi.Length < 1024 * 1024) return false;
                    byte[] probe = new byte[4096];
                    using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    int r = fs.Read(probe, 0, probe.Length);
                    return r >= 512 && !HasNonBinaryMagic(probe.AsSpan(0, r)) && !IsMostlyAsciiText(probe.AsSpan(0, r)) &&
                           (probe[0] == 0xB2 || probe[0] == 0xA0 || ContainsAscii(probe.AsSpan(0, r), "NOKIA"));
                }

                if (ext == ".rom")
                {
                    // Symbian / N-Gage phone ROM dumps are >= 1 MB and contain EPOC/Symbian/Nokia kernel markers
                    if (fi.Length < 1024 * 1024) return false;
                    byte[] probe = new byte[65536];
                    using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    int r = fs.Read(probe, 0, probe.Length);
                    if (r < 4096 || HasNonBinaryMagic(probe.AsSpan(0, r)) || IsMostlyAsciiText(probe.AsSpan(0, 4096))) return false;
                    if (ContainsAscii(probe.AsSpan(0, r), "ROMDIR")) return false; // Not PS2 BIOS

                    return ContainsAscii(probe.AsSpan(0, r), "EPOC") ||
                           ContainsAscii(probe.AsSpan(0, r), "Symbian") ||
                           ContainsAscii(probe.AsSpan(0, r), "EKERN") ||
                           ContainsAscii(probe.AsSpan(0, r), "EUSER") ||
                           ContainsAscii(probe.AsSpan(0, r), "NOKIA");
                }
            }
            catch { }
            return false;
        }

        public static bool IsBiosReady(string biosKey, string systemDir)
        {
            try
            {
                return biosKey switch
                {
                    "ps2" => Directory.Exists(Path.Combine(systemDir, "pcsx2", "bios")) &&
                             Directory.EnumerateFiles(Path.Combine(systemDir, "pcsx2", "bios")).Any(IsValidPs2MainBios),
                    "xbox" => HasAllXboxFiles(Path.Combine(systemDir, "xemu")),
                    "saturn" => IsValidSaturnBios(Path.Combine(systemDir, "sega_101.bin")) ||
                                IsValidSaturnBios(Path.Combine(systemDir, "mpr-17933.bin")),
                    "segacd" => IsValidSegaCdBios(Path.Combine(systemDir, "bios_CD_U.bin")) ||
                                IsValidSegaCdBios(Path.Combine(systemDir, "bios_CD_E.bin")) ||
                                IsValidSegaCdBios(Path.Combine(systemDir, "bios_CD_J.bin")),
                    "fds" => IsValidFdsBios(Path.Combine(systemDir, "disksys.rom")),
                    "atari5200" => IsValidAtari5200Bios(Path.Combine(systemDir, "5200.rom")),
                    "amiga" => Directory.Exists(systemDir) && Directory.EnumerateFiles(systemDir, "kick*.*").Any(IsValidAmigaKickstart),
                    "symbian" => Directory.Exists(Path.Combine(systemDir, "symbian")) && Directory.EnumerateFiles(Path.Combine(systemDir, "symbian")).Any(IsValidSymbianFirmware),
                    _ => true
                };
            }
            catch { return false; }
        }

        public static (string? Mcpx, string? FlashBios, string? Hdd) FindXboxSystemFiles(string xemuSystemDir)
        {
            if (!Directory.Exists(xemuSystemDir)) return (null, null, null);
            string? mcpx = null, bios = null, hdd = null;
            try
            {
                foreach (var f in Directory.EnumerateFiles(xemuSystemDir, "*.*", SearchOption.AllDirectories))
                {
                    switch (ClassifyXboxFile(f))
                    {
                        case XboxSystemFileKind.Mcpx: mcpx ??= f; break;
                        case XboxSystemFileKind.FlashBios: bios ??= f; break;
                        case XboxSystemFileKind.Hdd: hdd ??= f; break;
                    }
                    if (mcpx != null && bios != null && hdd != null) break;
                }
            }
            catch { }
            return (mcpx, bios, hdd);
        }

        public static bool HasAllXboxFiles(string xemuSystemDir)
        {
            var (m, b, h) = FindXboxSystemFiles(xemuSystemDir);
            return m != null && b != null && h != null;
        }

        public static string GetXboxMissingSummary(string xemuSystemDir)
        {
            var (m, b, h) = FindXboxSystemFiles(xemuSystemDir);
            var miss = new List<string>();
            if (m == null) miss.Add("MCPX (512B)");
            if (b == null) miss.Add("Flash BIOS");
            if (h == null) miss.Add("HDD (.qcow2)");
            return miss.Count == 0 ? "Ready ✓" : $"Missing: {string.Join(", ", miss)}";
        }
    }
}