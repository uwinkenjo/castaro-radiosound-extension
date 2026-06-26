# Troubleshooting

[← Documentation index](README.md)

## Diagnostic log

### Open from the app

Tray menu → **Open diagnostic log**

### Open manually

```
%AppData%\RadioSound\logs\radiosound-YYYY-MM-DD.log
```

Replace `YYYY-MM-DD` with today's date.

### Log levels

| Level | Meaning |
|-------|---------|
| `INFO` | Normal operation (start, routing, preset changes) |
| `WARN` | Recoverable issues (capture restart, routing correction) |
| `ERROR` | Failures (exceptions, failed device switch) |
| `METR` | Periodic audio metrics (RMS, buffer size, backend) |

Useful search terms: `Engine`, `DefaultAudioRouter`, `Tray`, `ProcessLoopback`, `Capture restart`, `Health check`.

---

## Common issues

| Problem | Likely cause | What to try |
|---------|--------------|-------------|
| No processed audio | No signal on capture device | Play music; verify Windows default is **CABLE Input** (VB-Cable mode) |
| Error when starting preset | VB-Cable not installed or routing blocked | Install [VB-Cable](https://vb-audio.com/Cable/), restart PC, run as Administrator |
| Windows default not CABLE Input | Policy API denied | Set **CABLE Input** manually in Windows Sound settings |
| Double audio / echo | HDMI/Display Audio or loopback limits | **Output Device** → physical speakers; install VB-Cable |
| Preset reverts to Off | Capture or playback error | Read log; restart app; check devices |
| Quiet parts still too quiet | AGC target too low | **Edit** → raise **Target level** slightly |
| Audio stops after long pause | Stream stall (auto-recovery) | Wait or restart preset; check log for `Capture restart` |
| Default device not restored | Hard process kill | Run app and **Quit** normally; set default in Windows |
| Buttons/text cut off in Edit | DPI scaling | Resize not available (fixed dialog); report if persistent |

---

## VB-Cable checklist

1. VB-Audio Virtual Cable installed and PC restarted
2. **CABLE Input** and **CABLE Output** visible in Windows Sound settings
3. Activating a preset sets Windows default to **CABLE Input**
4. **Output Device** points to real speakers/headphones (not a virtual device)
5. Music plays while a preset is active (routes into the cable)

If step 3 fails, run **RadioSound.exe** as Administrator once.

---

## Process loopback mode (no VB-Cable)

Requires Windows 10 build **20348** or newer.

1. Start music or video before or after enabling a preset
2. Other apps are muted once signal is detected — only processed audio should be heard
3. Avoid HDMI/Display Audio as the only output if possible

If capture never starts, the log shows `Waiting for audio signal` — ensure something is playing on the default device.

---

## Administrator note

Programmatic changes to the Windows default audio device may require elevated rights on some systems. If presets fail silently, try **Run as administrator**.

---

## Reset configuration

1. Quit the app (**Quit** from tray)
2. Delete or rename `%AppData%\RadioSound\settings.json`
3. Restart — factory defaults are recreated

Logs can be deleted independently; they are not required for operation.

## Related

- [Getting started — Installation](GETTING_STARTED.md#installation)
- [Audio & DSP](AUDIO.md)
- [Configuration](CONFIGURATION.md)
