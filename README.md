# Castaro RadioSound Extension — Documentation

**Version 0.1.0** — Copyright © 2026 Udo Winkenjohann

Windows tray application that applies broadcast-style radio processing to your PC audio output in real time.

## Documentation index

| Document | Audience | Contents |
|----------|----------|----------|
| [Getting started](GETTING_STARTED.md) | Everyone | Overview, features, requirements, quick start, installation |
| [User guide](USER_GUIDE.md) | End users | Tray menu, presets, Edit dialog, FM settings, output device |
| [Audio & DSP](AUDIO.md) | Power users | Signal routing, DSP chain, presets, parameter reference |
| [Configuration](CONFIGURATION.md) | Advanced users | `settings.json`, log files, AppData layout |
| [Troubleshooting](TROUBLESHOOTING.md) | Support | Diagnostic logs, common problems, fixes |
| [Developer guide](DEVELOPER.md) | Contributors | Build, CLI tools, project layout, MSI installer, license |

## Quick links

- **Build:** `dotnet build RadioSound\RadioSound.csproj -c Release`
- **Settings:** `%AppData%\RadioSound\settings.json`
- **Logs:** `%AppData%\RadioSound\logs\`
- **License:** [GPLv3](../LICENSE)

## See also

- [Project README](../README.md) — repository entry point
- [Original specification](../Info/readme.txt) — initial project brief
