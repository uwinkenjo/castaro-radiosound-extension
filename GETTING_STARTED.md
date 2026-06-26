# Getting started

[← Documentation index](README.md)

## Overview

Castaro RadioSound Extension simulates the sound of commercial radio stations — punchy, consistent loudness, controlled dynamics, and optional FM-style emphasis. After launch the app lives in the system tray. Choose a preset from the context menu and listen to your music, games, or streams with a “radio sound” applied live.

The application supports two capture modes:

- **VB-Audio Virtual Cable (recommended):** Windows routes music to *CABLE Input*; the app captures from *CABLE Output* and plays processed audio on a physical output device you choose.
- **Process loopback (fallback):** On Windows 10 build 20348 or newer, Windows can deliver system audio without the app's own playback stream. Other applications are muted while a preset is active so you hear only the processed signal.

On exit, shutdown, or logoff, the app restores your original Windows default audio device automatically.

## Features

- **Tray-only operation** — green/orange tray icon indicates active/off state
- **Six station presets** — Pop, Rock, Classic, Jazz, Talk, Electronic, plus **Off**
- **Live DSP** — AGC, 5-band multiband compression, limiter, clipper, stereo enhancement
- **FM pre-emphasis / de-emphasis** — optional per preset (50 µs EU / 75 µs US)
- **Per-preset editing** — adjust all DSP parameters; changes apply live
- **Output device selection** — route processed audio to any physical playback device
- **Automatic routing recovery** — watchdog keeps VB-Cable routing stable
- **Safe shutdown** — restores Windows default output on quit, crash, or logoff
- **Diagnostic logging** — daily log files for troubleshooting

## System requirements

| Requirement | Details |
|-------------|---------|
| **OS** | Windows 10 or Windows 11 (64-bit) |
| **Recommended OS build** | Windows 10 build **20348** or newer (process loopback fallback) |
| **Runtime** | .NET 10 (included in self-contained installer builds) |
| **Development** | .NET 10 SDK, Visual Studio 2022 or 2026 |
| **Optional** | [VB-Audio Virtual Cable](https://vb-audio.com/Cable/) (free) — recommended |

**Note:** HDMI / Display Audio devices often provide poor separation between original and processed audio. Prefer speakers, headphones, or a USB audio interface.

## Quick start

1. Open `RadioSound.sln` in Visual Studio (or run a built `RadioSound.exe`).
2. Press **F5** — splash screen, then tray icon.
3. Right-click the **headphones tray icon** (orange = Off, green = active).
4. **Castaro RadioSound** → choose a preset (e.g. **Pop**).
5. Play audio — you should hear the processed sound.

To turn processing off: **Castaro RadioSound** → **Off**.

## Installation

### From source (development)

```powershell
dotnet build C:\path\to\plugin\RadioSound\RadioSound.csproj -c Release
```

Executable:

```
RadioSound\bin\Release\net10.0-windows\RadioSound.exe
```

### Branding assets (optional)

If `Resources\castaro-web-studio-logo.png` exists:

```powershell
RadioSound.exe --generate-branding C:\path\to\plugin\RadioSound\Resources
```

### Windows installer (WiX)

See [Developer guide — Creating an installer](DEVELOPER.md#creating-an-installer). The MSI installs to `Program Files\RadioSound`.

### VB-Audio Virtual Cable (recommended)

1. Install [VB-Audio Virtual Cable](https://vb-audio.com/Cable/).
2. Restart Windows.
3. Activating a preset sets **CABLE Input** as the Windows default output.
4. Choose speakers/headphones under **Output Device** in the tray menu.

If routing fails, run as **Administrator** once or set **CABLE Input** manually in Windows Sound settings.

## Next steps

- [User guide](USER_GUIDE.md) — daily operation
- [Audio & DSP](AUDIO.md) — how processing works
- [Troubleshooting](TROUBLESHOOTING.md) — if something goes wrong
