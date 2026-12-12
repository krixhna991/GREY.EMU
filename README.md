# GREY.EMU

**GREY.EMU** is a Windows (x64) desktop game emulator built with C# and .NET 8 (WPF) that brings retro console, handheld, arcade, computer, and mobile gaming together inside a dark matte-black interface. Designed for everyday convenience, it combines a built-in Core Manager, BIOS verification tools, save states, cheat support, and controller compatibility so you can organize and launch games from one place.

---

### What GREY.EMU Offers
* **Unified Multi-System Library:** Browse, search, favorite, customize cover art, and organize ROMs across supported consoles, handhelds, arcade systems, microcomputers, Flash, Symbian, and J2ME.
* **Built-In Core Manager:** Install, update, and remove emulator cores with live progress feedback, alongside quick access to BIOS and firmware management.
* **Flexible Viewport & Modes:** Play Libretro cores, run Java ME (`.jar`) titles with a dedicated frame and virtual keypad, or launch supported standalone engines.
* **Gameplay & Display Controls:** Use auto-save and manual save slots, manage cheat codes, adjust playback speed, switch D-Pad or WASD layouts and custom key bindings, connect gamepads, toggle pixel and aspect options, and capture screenshots (`F12`).

---

### Getting Started
1. Head over to **Releases** and download **`GREY.EMU-Setup-v1.0.exe`**.
2. Run the installer and follow the setup wizard to install **GREY.EMU**.
3. Open **Core Manager** inside the app to download the cores you need, then add or drag and drop your games to start playing.

---

### Building from Source
* **Requirements:** Windows (x64) and .NET 8 SDK (`net8.0-windows`).
* **Run locally:** Open the project in VS Code or run `dotnet run` from the project root (`GREY.EMU.csproj`).
* **Installer script:** `installer.iss` is included for packaging builds with Inno Setup.
