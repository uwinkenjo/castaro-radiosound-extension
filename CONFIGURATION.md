# Configuration

[← Documentation index](README.md)

## AppData location

All user data:

```
%AppData%\RadioSound\
```

Typical full path:

```
C:\Users\<username>\AppData\Roaming\RadioSound\
```

## Files

| Path | Purpose |
|------|---------|
| `settings.json` | Active preset, DSP values, FM flags, device IDs |
| `logs\radiosound-YYYY-MM-DD.log` | Daily diagnostic log (one file per day) |

## settings.json

Written automatically on preset change, Edit dialog save, and quit. Human-readable JSON (indented, camelCase keys).

### Example structure

```json
{
  "activeStation": "Off",
  "presets": {
    "Pop": {
      "agcAttackMs": 220,
      "agcReleaseMs": 2800,
      "agcTargetDb": -11,
      "bandLowThresholdDb": -19,
      "bandLowMidThresholdDb": -15,
      "bandMidThresholdDb": -13,
      "bandHighMidThresholdDb": -12,
      "bandHighThresholdDb": -14,
      "bandLowRatio": 3,
      "bandLowMidRatio": 2.8,
      "bandMidRatio": 2.7,
      "bandHighMidRatio": 2.2,
      "bandHighRatio": 2,
      "bandAttackMs": 14,
      "bandReleaseMs": 170,
      "limiterCeilingDb": -0.6,
      "limiterAttackMs": 0.5,
      "limiterReleaseMs": 100,
      "clipperAmountDb": 0.9,
      "clipperHard": false,
      "stereoWidth": 1.12,
      "fmPreEmphasis": false,
      "fmPreEmphasisUs": 50
    },
    "Rock": { }
  },
  "fmEnabled": {
    "Pop": false,
    "Rock": false,
    "Classic": false,
    "Jazz": false,
    "Talk": false,
    "Electronic": false
  },
  "outputGainDb": 0,
  "playbackDeviceId": null,
  "lastPhysicalPlaybackDeviceId": "{windows-device-id}"
}
```

### Field reference

| Field | Type | Description |
|-------|------|-------------|
| `activeStation` | string | `Off`, `Pop`, `Rock`, `Classic`, `Jazz`, `Talk`, `Electronic` |
| `presets` | object | One `ProcessingSettings` object per editable preset |
| `fmEnabled` | object | FM emphasis on/off per preset |
| `outputGainDb` | number | Global output gain (dB), shared across presets |
| `playbackDeviceId` | string \| null | Selected output device; `null` = automatic |
| `lastPhysicalPlaybackDeviceId` | string \| null | Last physical device used in automatic mode |

### Editing safely

- Close the app before hand-editing `settings.json`
- Invalid or missing files fall back to factory defaults on next launch
- Missing preset entries are filled from `PresetDefaults` automatically

## Diagnostic logs

See [Troubleshooting](TROUBLESHOOTING.md) for log location, levels, and how to open them from the tray menu.

## Related

- [Audio & DSP — Settings reference](AUDIO.md#settings-reference)
- [User guide — Edit dialog](USER_GUIDE.md#edit-dialog)
