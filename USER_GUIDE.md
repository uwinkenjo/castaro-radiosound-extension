# User guide

[← Documentation index](README.md)

## Tray icon

| State | Icon color | Tooltip |
|-------|------------|---------|
| **Off** | Orange | `Castaro RadioSound (Off)` |
| **Preset active** | Green | `Castaro RadioSound - {Preset} ({Backend})` |

The tooltip may also show the active output device name.

## Context menu

Right-click the tray icon:

| Menu item | Description |
|-----------|-------------|
| **Castaro RadioSound** | Preset: Pop, Rock, Classic, Jazz, Talk, Electronic, or **Off** |
| **FM Settings** | Toggle **Pre-Emphasis / De-Emphasis** for the active preset |
| **Edit** | Settings dialog per preset |
| **Output Device** | Where processed audio is played |
| **Open diagnostic log** | Opens today's log file |
| **Info** | About dialog (version, copyright, license) |
| **Quit** | Exit and restore original Windows default audio |

A check mark shows the active preset, FM setting, or output device.

## First launch

On first start the app is **Off**. Your physical default output device is remembered. No processing until you choose a preset.

## Choosing a preset

1. Right-click tray icon → **Castaro RadioSound**
2. Click a preset name (Pop, Rock, …)
3. Icon turns **green**; tooltip shows preset and backend (`VB-Cable`, `Radio`, or `Audio`)

If activation fails (e.g. VB-Cable missing), the app returns to **Off** and writes details to the [diagnostic log](TROUBLESHOOTING.md).

## Output Device

| Option | Behavior |
|--------|----------|
| **Automatic (current output device)** | Last known physical default device |
| **{Device name}** | Processed audio on that physical device |

Virtual cable devices are never playback targets. With VB-Cable, music goes to **CABLE Input** (Windows default) while processed audio goes to the device selected here.

## Edit dialog

**Edit** → preset name. Four tabs:

| Tab | Contents |
|-----|----------|
| **AGC** | Attack, release, target level |
| **Multiband** | Five-band thresholds and ratios |
| **Limiter / Clipper** | Ceiling, attack, clip amount, hard/soft |
| **Stereo / FM** | Width, FM emphasis, time constant, output gain |

- Changes apply **live** while that preset is active
- **Default Settings** — restore factory values for this preset
- **Save** — persist to disk
- **Cancel** — discard unsaved changes

Scroll within a tab if all fields are not visible. See [Audio & DSP — Settings reference](AUDIO.md#settings-reference) for parameter details.

## FM Settings

FM pre-emphasis / de-emphasis simulates broadcast FM tonal balance.

- Toggle via **FM Settings** → **Pre-Emphasis / De-Emphasis** (active preset only)
- Time constant (50 µs EU / 75 µs US) in **Edit** → **Stereo / FM**

FM is **off** by default for all presets.

## Info dialog

**Info** shows application name, version, copyright, and GPL notice.

## Quitting

**Quit** or choosing **Off** restores your previous physical Windows default output device.

Audio routing is also restored on Windows logoff/shutdown and when the process exits unexpectedly (see [Audio & DSP — Shutdown](AUDIO.md#shutdown-and-recovery)).

## Related

- [Audio & DSP](AUDIO.md) — presets and processing
- [Configuration](CONFIGURATION.md) — saved settings location
- [Troubleshooting](TROUBLESHOOTING.md) — common issues
