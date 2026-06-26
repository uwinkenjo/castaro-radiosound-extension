# Developer guide

[← Documentation index](README.md)

## Prerequisites

- Windows 10/11
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Visual Studio 2022/2026 with **.NET desktop development** workload (recommended)
- **HeatWave Community Edition** (free Visual Studio extension) — required for opening/building `RadioSound.Setup` in the IDE
- WiX Toolset SDK 6.x is restored automatically via NuGet when building the setup project

## Solution

Open `RadioSound.sln` at the repository root.

| Project | Description |
|---------|-------------|
| `RadioSound` | Main WinForms tray application (.NET 10, Windows Forms) |
| `RadioSound.Setup` | WiX v4 MSI installer |

Set **RadioSound** as the startup project for debugging (**F5**).

## Build

```powershell
cd C:\path\to\plugin
dotnet build RadioSound\RadioSound.csproj -c Release
```

Output:

```
RadioSound\bin\Release\net10.0-windows\RadioSound.exe
```

Debug build:

```powershell
dotnet build RadioSound\RadioSound.csproj -c Debug
```

## Run without Visual Studio

```powershell
.\RadioSound\bin\Release\net10.0-windows\RadioSound.exe
```

## Dependencies

| Package | Version | Use |
|---------|---------|-----|
| NAudio | 2.3.0 | WASAPI capture/playback, device enumeration |

## Command-line tools

Internal maintenance modes (not used in normal tray operation):

| Command | Description |
|---------|-------------|
| `RadioSound.exe --export-icon <path.ico>` | Export tray/application icon to ICO |
| `RadioSound.exe --generate-branding <resourcesDir>` | Build splash logo from `castaro-web-studio-logo.png` |
| `RadioSound.exe --watch-parent <pid>` | Watchdog: restore audio routing when parent PID exits |

Example — regenerate branding:

```powershell
dotnet build RadioSound\RadioSound.csproj -c Release
.\RadioSound\bin\Release\net10.0-windows\RadioSound.exe --generate-branding .\RadioSound\Resources
```

MSBuild also runs `--generate-branding` before build when a previous `RadioSound.exe` and source logo exist (`RadioSound.csproj` → `GenerateBrandingLogo` target).

## Project structure

```
plugin/
├── LICENSE
├── README.md
├── docs/                       # Documentation (this folder)
├── RadioSound.sln
├── Info/
│   └── readme.txt
├── RadioSound/
│   ├── Program.cs              # Entry point, CLI modes
│   ├── TrayApplicationContext.cs
│   ├── TrayIconFactory.cs
│   ├── ExitAudioRestorer.cs
│   ├── ParentProcessWatcher.cs
│   ├── ShutdownForm.cs
│   ├── Audio/
│   │   ├── AudioEngine.cs      # Capture, playback, health monitor
│   │   ├── DspChain.cs         # Broadcast DSP
│   │   ├── DefaultAudioRouter.cs
│   │   ├── AudioDeviceSelector.cs
│   │   ├── ProcessLoopbackCapture.cs
│   │   └── ...
│   ├── UI/
│   │   ├── SettingsForm.cs
│   │   ├── InfoForm.cs
│   │   └── SplashForm.cs
│   ├── Models/                 # AppState, ProcessingSettings, StationType
│   ├── Presets/                # PresetDefaults
│   └── Services/               # SettingsStore, DiagnosticLogger
└── RadioSound.Setup/
    ├── Package.wxs
    └── RadioSound.Setup.wixproj
```

### Key components

| Component | Role |
|-----------|------|
| `TrayApplicationContext` | Tray UI, preset switching, routing watchdog |
| `AudioEngine` | Capture backends, DSP pipeline, health/recovery |
| `DefaultAudioRouter` | Windows default device via PolicyConfig API |
| `DspChain` | Real-time AGC, multiband, limiter, clipper, stereo/FM |
| `SettingsStore` | JSON persistence under `%AppData%\RadioSound` |
| `ParentProcessWatcher` | Detached process for debug-stop audio restore |

## Creating an installer

The setup project publishes `RadioSound` automatically (self-contained win-x64) via a `ProjectReference`.

```powershell
dotnet build RadioSound.Setup\RadioSound.Setup.wixproj -c Release
```

Output MSI:

```
RadioSound.Setup\bin\Release\RadioSoundSetup.msi
```

### Visual Studio: “project type not found”

`RadioSound.Setup` uses **WiX SDK 6** (`WixToolset.Sdk/6.0.2`), not legacy WiX v3 (Votive).

| Symptom | Cause | Fix |
|---------|-------|-----|
| GUID `b7dd6f7e-def8-4e67-b5b7-07ef123db6f0` not found | Old WiX v3 VS extension expected | Install **HeatWave Community Edition** (Extensions → Manage Extensions) |
| Project loads but does not build in IDE | HeatWave not installed | Same as above, or build via `dotnet build` |

Command-line builds work **without** any Visual Studio extension.

See also [RadioSound.Setup/README.md](../RadioSound.Setup/README.md).

Installer behavior (`Package.wxs`):

- Per-machine install to `Program Files\RadioSound`
- Start Menu and Desktop shortcuts
- Icon from `Assets\RadioSound.ico`

## Debugging tips

- App has no main window — look for the tray icon after **F5**
- Stopping the debugger triggers audio restore via `ParentProcessWatcher` and shutdown handlers
- Logs: `%AppData%\RadioSound\logs\`
- VB-Cable routing requires correct Windows default; check `DefaultAudioRouter` log lines

## License

**Castaro RadioSound Extension** — Copyright © 2026 Udo Winkenjohann

Licensed under the [GNU General Public License v3 (or later)](../LICENSE). Source files include GPL headers. `PackageLicenseExpression` in the csproj is `GPL-3.0-or-later`.
