# Audio & DSP

[← Documentation index](README.md)

## Audio architecture

### Mode 1: VB-Cable (preferred)

When VB-Audio Virtual Cable is installed:

```
[Apps] → Windows default (CABLE Input) → [Virtual cable] → CABLE Output
                                                              ↓
                                                    [RadioSound capture]
                                                              ↓
                                                         [DSP chain]
                                                              ↓
                                              [Physical output device]
```

1. Activating a preset sets **CABLE Input** as the Windows default playback device.
2. Capture from **CABLE Output** (continuous, no signal gate).
3. Processed audio on the device selected under **Output Device**.
4. **Routing watchdog** (~2.5 s) keeps Windows default on CABLE Input.
5. **Off** / **Quit** restores the previous physical default device.

### Mode 2: Process loopback (no VB-Cable)

On Windows 10 build 20348+ without VB-Cable:

1. **Process loopback** captures system audio excluding this app's playback.
2. Other sessions on the default device are **muted** after signal detection.
3. Only processed audio is heard on the default output.
4. Capture may switch exclude/include modes to find an active source.

### Feedback and echo avoidance

| Mechanism | Purpose |
|-----------|---------|
| VB-Cable routing | Separates music input and processed output |
| Process loopback exclude | Omits own playback from capture |
| Session silencing | Mutes other programs in loopback mode |
| Playback echo canceller | Legacy loopback compatibility |
| Health monitor | Restarts stalled capture/playback |

### Shutdown and recovery

Routing is restored when you choose **Off** or **Quit**, on session end, on process exit (including debugger stop), or when the **parent watchdog** detects unexpected termination.

---

## DSP processing chain

Per-channel signal flow (stereo interleaved):

```
Input
  → AGC (asymmetric envelope, peak detection, up to ~+15 dB boost)
  → 5-band crossover + per-band compression
  → Limiter (brickwall-style gain reduction)
  → Clipper (soft or hard)
  → Stereo enhancer (width control)
  → Optional FM de-emphasis (if FM enabled)
  → Output gain
```

### Frequency bands

| Band | Approx. range |
|------|----------------|
| Low | 20 Hz – 120 Hz |
| Low-mid | 120 Hz – 500 Hz |
| Mid | 500 Hz – 3 kHz |
| High-mid | 3 kHz – 12 kHz |
| High | 12 kHz – Nyquist |

Crossovers use biquad filter banks per channel (`ChannelFilterPath`).

### AGC behavior

Separate attack/release for envelope tracking and gain application. Tuned to lift quiet passages without excessive pumping on already-loud material.

---

## Presets

Factory profiles in `PresetDefaults.cs`:

| Preset | Character |
|--------|-------------|
| **Pop** | Bright, punchy, moderate clipping — hit-radio sound |
| **Rock** | More compression and clip drive |
| **Classic** | Gentler compression, slower AGC, lower clip |
| **Jazz** | Soft dynamics, minimal clipping |
| **Talk** | Mid-band focus for speech |
| **Electronic** | Tight lows, bright highs, higher clip |

FM emphasis is **off** by default. Enable per preset via tray **FM Settings** or the Edit dialog.

---

## Settings reference

### AGC tab

| Parameter | Unit | Description |
|-----------|------|-------------|
| Attack | ms | AGC response to rising level |
| Release | ms | AGC release of gain reduction |
| Target level | dB | Desired average program level |

### Multiband tab

| Parameter | Unit | Description |
|-----------|------|-------------|
| Low / Low-Mid / Mid / High-Mid / High Threshold | dB | Band compressor threshold |
| Low / Low-Mid / Mid / High-Mid / High Ratio | — | Compression ratio per band |
| Attack | ms | Band compressor attack |
| Release | ms | Band compressor release |

### Limiter / Clipper tab

| Parameter | Unit | Description |
|-----------|------|-------------|
| Limiter ceiling | dB | Maximum level before limiting |
| Limiter attack | ms | Limiter reaction speed |
| Clipper | dB | Clipping amount |
| Clipper mode | — | **Hard Clip** — hard vs soft clipping |

### Stereo / FM tab

| Parameter | Unit | Description |
|-----------|------|-------------|
| Stereo width | — | 1.0 = normal; higher = wider |
| Pre-Emphasis / De-Emphasis (FM) | — | FM-style tonal shaping |
| FM time constant | µs | 50 µs (EU) or 75 µs (US) |
| Output gain | dB | Global offset (shared across presets) |

## Related

- [User guide](USER_GUIDE.md) — how to change settings in the UI
- [Configuration](CONFIGURATION.md) — where values are stored
