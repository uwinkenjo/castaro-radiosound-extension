// Castaro RadioSound Extension
// Copyright (C) 2026 Udo Winkenjohann
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.

using System.Threading;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using RadioSound.Models;
using RadioSound.Services;

namespace RadioSound.Audio;

public sealed class AudioEngine : IDisposable
{
    private ProcessLoopbackCapture? _processCapture;
    private WasapiCapture? _wasapiCapture;
    private WasapiLoopbackCapture? _legacyLoopback;
    private WasapiOut? _playback;
    private BufferedWaveProvider? _buffer;
    private DspChain? _dsp;
    private SessionSilencer? _silencer;
    private MMDevice? _captureDevice;
    private MMDevice? _playbackDevice;
    private IReadOnlyList<(string Id, string Name)> _renderDevices = [];

    private WaveFormat _captureFormat = WaveFormat.CreateIeeeFloatWaveFormat(48000, 2);
    private WaveFormat _playbackFormat = WaveFormat.CreateIeeeFloatWaveFormat(48000, 2);

    private readonly object _sync = new();
    private readonly HashSet<int> _triedIncludePids = [];
    private float _outputGainLinear = 1f;
    private ProcessingSettings _settings = new();
    private bool _fmEnabled;
    private bool _running;
    private bool _playbackStarted;
    private AudioCaptureBackend _backend = AudioCaptureBackend.None;

    private int _silentCaptureCallbacks;
    private bool _silentWarnShown;
    private int _metricCounter;
    private bool _awaitingSignalCheck;
    private bool _otherSessionsSilenced;
    private bool _pendingSilenceVerification;
    private float _peakCaptureRmsSinceStart;
    private float _preSilencePeakRms;
    private float _postSilencePeakRms;
    private int _captureCallbacksSinceStart;
    private int _signalConfirmStreak;
    private int _includeRetryCounter;
    private int _postSilenceVerifyCallbacks;
    private bool _idleWaitAnnounced;
    private ProcessLoopbackMode _processLoopbackMode = ProcessLoopbackMode.ExcludeTargetProcessTree;
    private uint _processLoopbackTargetPid;

    private System.Threading.Timer? _healthTimer;
    private DateTime _lastCaptureUtc = DateTime.MinValue;
    private int _playbackStallTicks;
    private volatile bool _captureRestartScheduled;
    private DateTime _lastCaptureRestartUtc = DateTime.MinValue;

    private const int SilentCaptureWarnThreshold = 150;
    private const int SignalCheckCallbacks = 120;
    private const int SignalConfirmCallbacks = 12;
    private const int IncludeRetryInterval = 40;
    private const int PostSilenceVerifyCallbacks = 35;
    private const float SignalThreshold = 0.025f;
    private const float PostSilenceMinRatio = 0.18f;
    private const int MetricInterval = 40;
    private const int WasapiLatencyMs = 50;
    private const int HealthCheckIntervalMs = 250;
    private const int CaptureIdleThresholdMs = 450;
    private const int KeepAliveChunkMs = 25;
    private const int PlaybackBufferLowMs = 120;
    private const int PlaybackStallTicksBeforeReset = 6;
    private const int CaptureRestartCooldownMs = 12000;
    private const int CaptureRestartDelayMs = 500;

    private const float ProcessedBoostDb = 3f;
    private const float MaxOutputLinear = 1f;

    public AudioCaptureBackend ActiveBackend => _backend;
    public string? ActiveDeviceName => _playbackDevice?.FriendlyName;
    public string? ActiveCaptureDeviceName => _captureDevice?.FriendlyName;
    public bool IsRunning => _running;

    public void Start(ProcessingSettings settings, bool fmEnabled, float outputGainDb, string? playbackDeviceId = null)
    {
        Stop();
        _settings = settings.Clone();
        _fmEnabled = fmEnabled;
        _outputGainLinear = MathF.Pow(10f, outputGainDb / 20f + ProcessedBoostDb);
        ResetRuntimeState();

        DiagnosticLogger.Info("Engine",
            $"Start | OS={Environment.OSVersion} | Build={Environment.OSVersion.Version.Build} | " +
            $"ProcessLoopback={ProcessLoopbackCapture.IsSupported()} | PID={Environment.ProcessId}");

        try
        {
            using var enumerator = new MMDeviceEnumerator();
            _renderDevices = AudioDeviceSelector.ListRenderDevices();
            var defaultRender = AudioDeviceSelector.GetDefaultRenderDevice(enumerator);
            var cableInput = AudioDeviceSelector.FindVirtualCableInput(enumerator, _renderDevices);

            if (cableInput != null)
            {
                if (!AudioDeviceSelector.IsVirtualCableInput(defaultRender.FriendlyName))
                {
                    throw new InvalidOperationException(
                        "VB-Cable is installed, but the Windows default is not CABLE Input. " +
                        "Start Radio Sound as administrator if needed, or set CABLE Input as the default output manually.");
                }

                _captureDevice = cableInput;
                _playbackDevice = AudioDeviceSelector.ResolvePlaybackDevice(
                    enumerator, playbackDeviceId, _renderDevices);

                DiagnosticLogger.Info("Engine",
                    $"VB-Cable mode | Music=CABLE Input | Output={_playbackDevice.FriendlyName}");

                StartVirtualCableLoopback(enumerator);
                EnsureOwnSessionAudible(_playbackDevice);
                StartHealthMonitor();
                return;
            }

            if (!ProcessLoopbackCapture.IsSupported())
            {
                throw new InvalidOperationException(
                    "VB-Audio Virtual Cable is required on this Windows version (free from vb-audio.com). " +
                    "Alternatively, Windows 10 build 20348 or newer is required for process loopback.");
            }

            _captureDevice = defaultRender;
            _playbackDevice = defaultRender;

            DiagnosticLogger.Info("Engine",
                $"Default device={_playbackDevice.FriendlyName} | ID={_playbackDevice.ID} | Devices={_renderDevices.Count}");

            if (AudioDeviceSelector.IsDisplayOrHdmiDevice(_playbackDevice.FriendlyName))
            {
                DiagnosticLogger.Warn("Engine",
                    "HDMI/Display Audio as default - separation of original/effect is often limited.");
            }

            if (AudioEnvironment.HasVirtualCableInstalled(_renderDevices) &&
                !AudioDeviceSelector.IsVirtualCableInput(defaultRender.FriendlyName))
            {
                DiagnosticLogger.Info("Engine",
                    "VB-Cable detected - set Windows default to CABLE Input and choose output in the tray.");
            }

            _silencer = new SessionSilencer();

            _running = true;
            if (!TryStartProcessLoopbackExclude() && !TryStartProcessLoopbackInclude())
            {
                _running = false;
                throw StartProcessLoopbackFailed();
            }

            _awaitingSignalCheck = true;
            DiagnosticLogger.Info("Engine",
                $"Backend=ProcessLoopback | Mode={_processLoopbackMode} | TargetPID={_processLoopbackTargetPid}");

            EnsureOwnSessionAudible(_playbackDevice);
            StartHealthMonitor();
        }
        catch (Exception ex)
        {
            DiagnosticLogger.Error("Engine", "Start failed", ex);
            Stop();
            throw;
        }
    }

    private void ResetRuntimeState()
    {
        _silentCaptureCallbacks = 0;
        _metricCounter = 0;
        _playbackStarted = false;
        _silentWarnShown = false;
        _awaitingSignalCheck = false;
        _otherSessionsSilenced = false;
        _pendingSilenceVerification = false;
        _peakCaptureRmsSinceStart = 0f;
        _preSilencePeakRms = 0f;
        _postSilencePeakRms = 0f;
        _captureCallbacksSinceStart = 0;
        _signalConfirmStreak = 0;
        _includeRetryCounter = 0;
        _postSilenceVerifyCallbacks = 0;
        _idleWaitAnnounced = false;
        _triedIncludePids.Clear();
        _processLoopbackMode = ProcessLoopbackMode.ExcludeTargetProcessTree;
        _processLoopbackTargetPid = (uint)Environment.ProcessId;
    }

    private static InvalidOperationException StartProcessLoopbackFailed() =>
        new("Process loopback could not be started. Play music on the default output device and try again.");

    public void ApplyPreset(ProcessingSettings settings, bool fmEnabled, float outputGainDb)
    {
        _settings = settings.Clone();
        _fmEnabled = fmEnabled;
        _outputGainLinear = MathF.Pow(10f, outputGainDb / 20f + ProcessedBoostDb);

        if (!_running) return;

        DiagnosticLogger.Info("Engine", "Preset applied (DSP reset)");
        PrepareForPresetTransition();

        lock (_sync)
            _dsp?.Configure(_captureFormat.SampleRate, _settings, _fmEnabled);
    }

    private void PrepareForPresetTransition()
    {
        _playbackStarted = false;
        FlushPlaybackBuffer();
    }

    private void FlushPlaybackBuffer()
    {
        if (_buffer == null) return;
        _buffer.ClearBuffer();
        try { _playback?.Stop(); } catch { /* ignore */ }
    }

    private void StartVirtualCableLoopback(MMDeviceEnumerator enumerator)
    {
        StopCaptureOnly();

        _backend = AudioCaptureBackend.VirtualCableLoopback;
        var cableOutput = AudioDeviceSelector.FindVirtualCableOutput(enumerator);

        if (cableOutput != null)
        {
            _captureDevice = cableOutput;
            _wasapiCapture = new WasapiCapture(cableOutput);
            _wasapiCapture.DataAvailable += OnCaptureData;
            _wasapiCapture.RecordingStopped += OnCaptureStopped;
            _captureFormat = WaveFormatHelper.Normalize(_wasapiCapture.WaveFormat);

            DiagnosticLogger.Info("Engine",
                $"VB-Cable Capture={cableOutput.FriendlyName} | Format={DescribeFormat(_captureFormat)}");
        }
        else
        {
            DiagnosticLogger.Warn("Engine", "CABLE Output not found - fallback loopback on CABLE Input");
            _legacyLoopback = new WasapiLoopbackCapture(_captureDevice);
            _legacyLoopback.DataAvailable += OnCaptureData;
            _legacyLoopback.RecordingStopped += OnCaptureStopped;
            _captureFormat = WaveFormatHelper.Normalize(_legacyLoopback.WaveFormat);

            DiagnosticLogger.Info("Engine",
                $"VB-Cable Loopback={_captureDevice!.FriendlyName} | Format={DescribeFormat(_captureFormat)}");
        }

        InitPlaybackPipeline();

        _awaitingSignalCheck = false;
        _otherSessionsSilenced = true;
        _running = true;

        if (_wasapiCapture != null)
            _wasapiCapture.StartRecording();
        else
            _legacyLoopback!.StartRecording();

        DiagnosticLogger.Info("Engine", "VB-Cable: continuous capture active (no signal gate)");
    }

    private IEnumerable<WaveFormat> BuildCaptureFormatCandidates()
    {
        var candidates = new List<WaveFormat>();

        if (_captureDevice != null)
        {
            try
            {
                candidates.Add(WaveFormatHelper.Normalize(
                    _captureDevice.AudioClient.MixFormat.AsStandardWaveFormat()));
            }
            catch
            {
                // Fallback formats below.
            }
        }

        candidates.Add(WaveFormat.CreateIeeeFloatWaveFormat(48000, 2));
        candidates.Add(new WaveFormat(48000, 16, 2));
        candidates.Add(new WaveFormat(44100, 16, 2));
        return candidates;
    }

    private bool TryStartProcessLoopbackExclude() =>
        TryStartProcessLoopback((uint)Environment.ProcessId, ProcessLoopbackMode.ExcludeTargetProcessTree);

    private bool TryStartProcessLoopbackInclude()
    {
        if (_captureDevice == null) return false;

        var sessions = AudioSessionHelper.GetPlaybackSessionPids(_captureDevice, Environment.ProcessId);
        DiagnosticLogger.Info("Engine", $"Active audio sessions for include: {sessions.Count}");

        foreach (var (pid, peak) in sessions)
        {
            if (_triedIncludePids.Contains(pid))
                continue;

            DiagnosticLogger.Info("Engine", $"Include mode for PID={pid} (Peak={peak:F3})");
            if (TryStartProcessLoopback((uint)pid, ProcessLoopbackMode.IncludeTargetProcessTree))
                return true;

            _triedIncludePids.Add(pid);
        }

        return false;
    }

    private bool TryStartProcessLoopback(uint targetPid, ProcessLoopbackMode mode)
    {
        foreach (var format in BuildCaptureFormatCandidates()
                     .DistinctBy(f => $"{f.SampleRate}:{f.BitsPerSample}:{f.Encoding}"))
        {
            try
            {
                DiagnosticLogger.Info("ProcessLoopback",
                    $"Trying Mode={mode} PID={targetPid} Format={format.SampleRate}Hz/{format.BitsPerSample}bit/{format.Encoding}");
                if (TryActivateProcessLoopback(format, targetPid, mode))
                    return true;
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("ProcessLoopback",
                    $"Mode={mode} PID={targetPid} Format={format.SampleRate}Hz failed", ex);
                CleanupProcessCapture();
            }
        }

        return false;
    }

    private bool TryActivateProcessLoopback(WaveFormat captureFormat, uint targetPid, ProcessLoopbackMode mode)
    {
        _processCapture = ProcessLoopbackCapture
            .CreateAsync(captureFormat, targetPid, mode)
            .GetAwaiter()
            .GetResult();

        _processCapture.DataAvailable += OnCaptureData;
        _processCapture.RecordingStopped += OnCaptureStopped;
        _captureFormat = WaveFormatHelper.Normalize(_processCapture.WaveFormat);
        _backend = AudioCaptureBackend.ProcessLoopback;
        _processLoopbackMode = mode;
        _processLoopbackTargetPid = targetPid;

        DiagnosticLogger.Info("Engine", $"Capture-Format={DescribeFormat(_captureFormat)}");

        InitPlaybackPipeline();
        _processCapture.StartRecording();
        return true;
    }

    private void CleanupProcessCapture()
    {
        if (_processCapture == null) return;

        _processCapture.DataAvailable -= OnCaptureData;
        _processCapture.RecordingStopped -= OnCaptureStopped;
        try { _processCapture.StopRecording(); } catch { /* ignore */ }
        _processCapture.Dispose();
        _processCapture = null;
    }

    private void BeginSilenceVerification()
    {
        _preSilencePeakRms = _peakCaptureRmsSinceStart;
        _postSilencePeakRms = 0f;
        _postSilenceVerifyCallbacks = 0;
        _pendingSilenceVerification = true;

        var silenced = _silencer!.SilenceOtherSessions(_captureDevice!, Environment.ProcessId);
        _otherSessionsSilenced = true;

        DiagnosticLogger.Info("Engine",
            $"Muting active | Mode={_processLoopbackMode} | Sessions={silenced} | Peak before={_preSilencePeakRms:F4}");
    }

    private void CompleteSilenceVerification(bool success)
    {
        _pendingSilenceVerification = false;

        if (!success)
        {
            DiagnosticLogger.Warn("Engine",
                "Mute verification failed - capture continues, waiting for signal.");
            _silencer?.Restore();
            _otherSessionsSilenced = false;
            _awaitingSignalCheck = true;
            ResetSignalTracking();
            return;
        }

        _awaitingSignalCheck = false;

        DiagnosticLogger.Info("Engine",
            $"Radio mode ready | capture stable after muting | PostPeak={_postSilencePeakRms:F4}");
    }

    private bool TrySwitchCapturePath()
    {
        if (_captureDevice == null)
            return false;

        if (_processLoopbackMode == ProcessLoopbackMode.IncludeTargetProcessTree)
            _triedIncludePids.Add((int)_processLoopbackTargetPid);

        _silencer?.Restore();
        _otherSessionsSilenced = false;
        _pendingSilenceVerification = false;

        StopCaptureOnly();
        PrepareForPresetTransition();
        ResetSignalTracking();

        if (_processLoopbackMode == ProcessLoopbackMode.ExcludeTargetProcessTree)
        {
            if (TryStartProcessLoopbackInclude())
            {
                _awaitingSignalCheck = true;
                DiagnosticLogger.Warn("Engine", $"Capture switched -> Include PID={_processLoopbackTargetPid}");
                return true;
            }
        }
        else if (TryStartProcessLoopbackInclude())
        {
            _awaitingSignalCheck = true;
            DiagnosticLogger.Warn("Engine", $"Capture switched -> Include PID={_processLoopbackTargetPid}");
            return true;
        }

        if (_processLoopbackMode != ProcessLoopbackMode.ExcludeTargetProcessTree &&
            TryStartProcessLoopbackExclude())
        {
            _awaitingSignalCheck = true;
            DiagnosticLogger.Warn("Engine", "Capture switched -> Exclude mode");
            return true;
        }

        return false;
    }

    private void ResetWaitingForSignalCounters()
    {
        _captureCallbacksSinceStart = 0;
        _includeRetryCounter = 0;
        _signalConfirmStreak = 0;
        _peakCaptureRmsSinceStart = 0f;
    }

    private void AnnounceIdleWait()
    {
        if (_idleWaitAnnounced)
            return;

        _idleWaitAnnounced = true;
        var msg = _backend == AudioCaptureBackend.VirtualCableLoopback
            ? "Waiting for signal on CABLE Input - capture continues."
            : "Waiting for audio signal - capture continues.";
        DiagnosticLogger.Info("Engine", msg);
    }

    private void ResetSignalTracking()
    {
        _peakCaptureRmsSinceStart = 0f;
        _preSilencePeakRms = 0f;
        _postSilencePeakRms = 0f;
        _captureCallbacksSinceStart = 0;
        _signalConfirmStreak = 0;
        _includeRetryCounter = 0;
        _postSilenceVerifyCallbacks = 0;
    }

    private bool EvaluateCaptureSignal(float captureRms)
    {
        if (_backend == AudioCaptureBackend.VirtualCableLoopback)
            return false;

        if (captureRms > _peakCaptureRmsSinceStart)
            _peakCaptureRmsSinceStart = captureRms;

        if (_pendingSilenceVerification)
            return false;

        if (!_awaitingSignalCheck)
            return false;

        _captureCallbacksSinceStart++;
        _includeRetryCounter++;

        if (captureRms >= SignalThreshold)
            _signalConfirmStreak++;
        else
            _signalConfirmStreak = 0;

        if (_signalConfirmStreak >= SignalConfirmCallbacks && _peakCaptureRmsSinceStart >= SignalThreshold)
        {
            _idleWaitAnnounced = false;
            BeginSilenceVerification();
            return false;
        }

        if (_backend == AudioCaptureBackend.ProcessLoopback &&
            _includeRetryCounter >= IncludeRetryInterval &&
            _peakCaptureRmsSinceStart < SignalThreshold &&
            TrySwitchCapturePath())
        {
            return true;
        }

        if (_captureCallbacksSinceStart < SignalCheckCallbacks)
            return false;

        AnnounceIdleWait();
        ResetWaitingForSignalCounters();
        return false;
    }

    private void TrackSilenceVerification(float captureRms)
    {
        if (!_pendingSilenceVerification)
            return;

        _postSilenceVerifyCallbacks++;
        if (captureRms > _postSilencePeakRms)
            _postSilencePeakRms = captureRms;

        if (_postSilenceVerifyCallbacks < PostSilenceVerifyCallbacks)
            return;

        var ratio = _preSilencePeakRms > 0.0001f
            ? _postSilencePeakRms / _preSilencePeakRms
            : 0f;

        DiagnosticLogger.Info("Engine",
            $"Muting verified | Pre={_preSilencePeakRms:F4} | Post={_postSilencePeakRms:F4} | Ratio={ratio:F2}");

        CompleteSilenceVerification(ratio >= PostSilenceMinRatio);
    }

    private bool IsReadyForPlayback()
    {
        if (_backend == AudioCaptureBackend.VirtualCableLoopback)
            return true;

        return !_awaitingSignalCheck && !_pendingSilenceVerification && _otherSessionsSilenced;
    }

    private void InitPlaybackPipeline()
    {
        _dsp = new DspChain();
        TryInitWasapiPlayback();
        lock (_sync)
            _dsp.Configure(_captureFormat.SampleRate, _settings, _fmEnabled);
    }

    private void TryInitWasapiPlayback()
    {
        _playback?.Dispose();
        _playbackFormat = WaveFormat.CreateIeeeFloatWaveFormat(_captureFormat.SampleRate, 2);

        _buffer = new BufferedWaveProvider(_playbackFormat)
        {
            BufferLength = _playbackFormat.AverageBytesPerSecond * 6,
            DiscardOnBufferOverflow = true,
            ReadFully = false
        };

        try
        {
            _playback = new WasapiOut(_playbackDevice!, AudioClientShareMode.Shared, true, WasapiLatencyMs);
            _playback.Init(_buffer);
            _playback.PlaybackStopped += OnPlaybackStopped;
        }
        catch (Exception ex)
        {
            DiagnosticLogger.Warn("Engine", $"Float playback failed, fallback to 16-bit PCM: {ex.Message}");
            _playbackFormat = new WaveFormat(_captureFormat.SampleRate, 16, 2);
            _buffer = new BufferedWaveProvider(_playbackFormat)
            {
                BufferLength = _playbackFormat.AverageBytesPerSecond * 6,
                DiscardOnBufferOverflow = true,
                ReadFully = false
            };
            _playback = new WasapiOut(_playbackDevice!, AudioClientShareMode.Shared, true, WasapiLatencyMs);
            _playback.Init(_buffer);
            _playback.PlaybackStopped += OnPlaybackStopped;
        }

        DiagnosticLogger.Info("Engine", $"Playback-Format={DescribeFormat(_playbackFormat)}");
    }

    private static string DescribeFormat(WaveFormat f) =>
        $"{f.SampleRate}Hz/{f.BitsPerSample}bit/{f.Encoding}/{f.Channels}ch";

    private static void EnsureOwnSessionAudible(MMDevice device)
    {
        try
        {
            var sessions = device.AudioSessionManager.Sessions;
            for (var i = 0; i < sessions.Count; i++)
            {
                try
                {
                    if ((int)sessions[i].GetProcessID != Environment.ProcessId)
                        continue;

                    var vol = sessions[i].SimpleAudioVolume;
                    vol.Volume = 1f;
                    vol.Mute = false;
                }
                catch
                {
                    // ignore
                }
            }
        }
        catch
        {
            // ignore
        }
    }

    public void UpdateProcessing(ProcessingSettings settings, bool fmEnabled, float outputGainDb) =>
        ApplyPreset(settings, fmEnabled, outputGainDb);

    public void Stop()
    {
        lock (_sync)
        {
            _running = false;
        }

        StopHealthMonitor();

        lock (_sync)
        {
            StopCaptureOnly();

            if (_playback != null)
            {
                _playback.PlaybackStopped -= OnPlaybackStopped;
                try { _playback.Stop(); } catch { /* ignore */ }
                _playback.Dispose();
                _playback = null;
            }

            _buffer = null;
            _dsp?.Dispose();
            _dsp = null;
            _backend = AudioCaptureBackend.None;
            _playbackStarted = false;

            _silencer?.Dispose();
            _silencer = null;
            _captureDevice = null;
            _playbackDevice = null;
            _renderDevices = [];
        }

        DiagnosticLogger.Info("Engine", "Stop");
    }

    private void StopCaptureOnly()
    {
        CleanupProcessCapture();

        if (_wasapiCapture != null)
        {
            _wasapiCapture.DataAvailable -= OnCaptureData;
            _wasapiCapture.RecordingStopped -= OnCaptureStopped;
            try { _wasapiCapture.StopRecording(); } catch { /* ignore */ }
            _wasapiCapture.Dispose();
            _wasapiCapture = null;
        }

        if (_legacyLoopback == null) return;

        _legacyLoopback.DataAvailable -= OnCaptureData;
        _legacyLoopback.RecordingStopped -= OnCaptureStopped;
        try { _legacyLoopback.StopRecording(); } catch { /* ignore */ }
        _legacyLoopback.Dispose();
        _legacyLoopback = null;
    }

    private void OnCaptureData(object? sender, WaveInEventArgs e)
    {
        if (!_running) return;

        try
        {
            ProcessCaptureData(e);
        }
        catch (Exception ex)
        {
            DiagnosticLogger.Error("Engine", "Capture callback failed", ex);
        }
    }

    private void ProcessCaptureData(WaveInEventArgs e)
    {
        _lastCaptureUtc = DateTime.UtcNow;

        float[] input;
        try
        {
            input = AudioSampleConverter.ToFloatInterleaved(_captureFormat, e.Buffer, e.BytesRecorded);
        }
        catch (Exception ex)
        {
            DiagnosticLogger.Error("Engine", "Audio input", ex);
            return;
        }

        if (input.Length == 0) return;

        var captureRms = AudioFormatUtil.ComputeRms(input);
        if (EvaluateCaptureSignal(captureRms))
            return;

        TrackSilenceVerification(captureRms);
        if (!_running) return;

        TrackCaptureLevel(captureRms);

        if (_buffer == null || _dsp == null) return;

        var output = new float[input.Length];
        lock (_sync)
            _dsp.Process(input, output, Math.Min(_outputGainLinear, MaxOutputLinear));

        var outputRms = AudioFormatUtil.ComputeRms(output);

        byte[] bytes;
        try
        {
            if (_playbackFormat.Encoding == WaveFormatEncoding.IeeeFloat &&
                _playbackFormat.SampleRate == _captureFormat.SampleRate)
            {
                bytes = AudioSampleConverter.ToPlaybackBytes(_playbackFormat, output);
            }
            else
            {
                var resampled = AudioSampleConverter.ResampleStereo(
                    output, _captureFormat.SampleRate, _playbackFormat.SampleRate);
                bytes = AudioSampleConverter.ToPlaybackBytes(_playbackFormat, resampled);
            }
        }
        catch (Exception ex)
        {
            DiagnosticLogger.Error("Engine", "Audio output", ex);
            return;
        }

        if (!IsReadyForPlayback())
            return;

        _buffer.AddSamples(bytes, 0, bytes.Length);
        LogMetrics(captureRms, outputRms);
        TryStartPlayback();
    }

    private void TryStartPlayback()
    {
        if (_playbackStarted || _buffer == null || _playback == null)
            return;

        if (_buffer.BufferedBytes <= _playbackFormat.AverageBytesPerSecond / 8)
            return;

        _playbackStarted = true;
        _playbackStallTicks = 0;

        AudioStaExecutor.Post(() =>
        {
            if (!_running || _playback == null)
            {
                _playbackStarted = false;
                return;
            }

            try
            {
                _playback.Play();
                if (_playbackDevice != null)
                    EnsureOwnSessionAudible(_playbackDevice);
                DiagnosticLogger.Info("Engine",
                    $"Playback started on {_playbackDevice?.FriendlyName ?? "Output"}");
            }
            catch (Exception ex)
            {
                _playbackStarted = false;
                DiagnosticLogger.Error("Engine", "Failed to start playback", ex);
            }
        });
    }

    private void LogMetrics(float captureRms, float outputRms)
    {
        _metricCounter++;
        if (_metricCounter % MetricInterval != 0) return;

        DiagnosticLogger.Metric("Engine",
            $"Backend={_backend} | Mode={_processLoopbackMode} | PID={_processLoopbackTargetPid} | " +
            $"CapRMS={captureRms:F4} | OutRMS={outputRms:F4} | Buffer={_buffer?.BufferedBytes ?? 0}B | Playing={_playbackStarted}");
    }

    private void TrackCaptureLevel(float rms)
    {
        if (rms < 0.0001f)
        {
            _silentCaptureCallbacks++;
            if (_silentCaptureCallbacks == SilentCaptureWarnThreshold && !_silentWarnShown)
            {
                _silentWarnShown = true;
                var msg = _backend == AudioCaptureBackend.VirtualCableLoopback
                    ? "No signal on CABLE Input right now - capture keeps waiting."
                    : "No audio signal right now - capture keeps waiting.";
                DiagnosticLogger.Warn("Engine", msg);
            }
        }
        else
        {
            _silentCaptureCallbacks = 0;
            if (_silentWarnShown && rms >= SignalThreshold)
            {
                _silentWarnShown = false;
                DiagnosticLogger.Info("Engine", "Audio signal detected again.");
            }
        }
    }

    private void OnCaptureStopped(object? sender, StoppedEventArgs e)
    {
        if (!_running)
            return;

        if (e.Exception != null)
            DiagnosticLogger.Error("Engine", "Capture stopped", e.Exception);
        else
            DiagnosticLogger.Warn("Engine", "Capture ended unexpectedly - attempting restart.");

        ScheduleCaptureRestart();
    }

    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        if (!_running)
            return;

        _playbackStarted = false;
        if (e.Exception != null)
            DiagnosticLogger.Error("Engine", "WASAPI playback stopped", e.Exception);
        else
            DiagnosticLogger.Warn("Engine", "WASAPI playback stopped - will restart if needed.");
    }

    private void StartHealthMonitor()
    {
        StopHealthMonitor();
        _lastCaptureUtc = DateTime.UtcNow;
        _playbackStallTicks = 0;
        _healthTimer = new System.Threading.Timer(_ => OnHealthCheck(), null, HealthCheckIntervalMs, HealthCheckIntervalMs);
    }

    private void StopHealthMonitor()
    {
        _healthTimer?.Dispose();
        _healthTimer = null;
    }

    private void OnHealthCheck()
    {
        if (!_running)
            return;

        try
        {
            lock (_sync)
            {
                if (!_running || _buffer == null || _playback == null)
                    return;

                if (IsReadyForPlayback())
                    MaintainPlaybackBuffer();

                MaintainPlaybackState();
            }
        }
        catch (Exception ex)
        {
            DiagnosticLogger.Error("Engine", "Health check failed", ex);
        }
    }

    private void MaintainPlaybackBuffer()
    {
        var idleMs = _lastCaptureUtc == DateTime.MinValue
            ? double.MaxValue
            : (DateTime.UtcNow - _lastCaptureUtc).TotalMilliseconds;

        if (idleMs <= CaptureIdleThresholdMs)
            return;

        var targetBytes = _playbackFormat.AverageBytesPerSecond * PlaybackBufferLowMs / 1000;
        if (_buffer.BufferedBytes >= targetBytes)
            return;

        var frames = Math.Max(1, _playbackFormat.SampleRate * KeepAliveChunkMs / 1000);
        var byteCount = frames * _playbackFormat.Channels * (_playbackFormat.BitsPerSample / 8);
        _buffer.AddSamples(new byte[byteCount], 0, byteCount);
    }

    private void MaintainPlaybackState()
    {
        if (_buffer.BufferedBytes == 0 && _playbackStarted)
        {
            _playbackStallTicks++;
            if (_playbackStallTicks >= PlaybackStallTicksBeforeReset)
            {
                _playbackStarted = false;
                _playbackStallTicks = 0;
                try { _playback?.Stop(); } catch { /* ignore */ }
                DiagnosticLogger.Warn("Engine", "Playback buffer empty - rebuilding playback.");
            }

            return;
        }

        _playbackStallTicks = 0;

        if (!_playbackStarted)
        {
            TryStartPlayback();
            return;
        }

        if (_playback!.PlaybackState == PlaybackState.Stopped && _buffer.BufferedBytes > 0)
        {
            ResumePlaybackIfNeeded();
        }
    }

    private void ResumePlaybackIfNeeded()
    {
        AudioStaExecutor.Post(() =>
        {
            if (!_running || _playback == null || _buffer == null || _buffer.BufferedBytes == 0)
                return;

            try
            {
                _playback.Play();
                if (_playbackDevice != null)
                    EnsureOwnSessionAudible(_playbackDevice);
                DiagnosticLogger.Info("Engine", "Playback resumed after interruption.");
            }
            catch (Exception ex)
            {
                _playbackStarted = false;
                DiagnosticLogger.Error("Engine", "Failed to resume playback", ex);
            }
        });
    }

    private void ScheduleCaptureRestart()
    {
        if (!_running || _captureRestartScheduled)
            return;

        var sinceLast = (DateTime.UtcNow - _lastCaptureRestartUtc).TotalMilliseconds;
        if (_lastCaptureRestartUtc != DateTime.MinValue && sinceLast < CaptureRestartCooldownMs)
            return;

        _captureRestartScheduled = true;
        System.Threading.Timer? delayTimer = null;
        delayTimer = new System.Threading.Timer(_ =>
        {
            delayTimer?.Dispose();
            AudioStaExecutor.Post(ExecuteCaptureRestart);
        }, null, CaptureRestartDelayMs, Timeout.Infinite);
    }

    private void ExecuteCaptureRestart()
    {
        try
        {
            lock (_sync)
            {
                _captureRestartScheduled = false;
                if (!_running)
                    return;

                var sinceLast = (DateTime.UtcNow - _lastCaptureRestartUtc).TotalMilliseconds;
                if (_lastCaptureRestartUtc != DateTime.MinValue && sinceLast < CaptureRestartCooldownMs)
                    return;

                RestartCaptureIfRunning();
                _lastCaptureRestartUtc = DateTime.UtcNow;
            }
        }
        catch (Exception ex)
        {
            _captureRestartScheduled = false;
            DiagnosticLogger.Error("Engine", "Capture restart failed", ex);
        }
    }

    private void RestartCaptureIfRunning()
    {
        if (!_running)
            return;

        if (_backend == AudioCaptureBackend.VirtualCableLoopback)
        {
            if (TryRestartVirtualCableCapture())
                return;
        }
        else if (_backend == AudioCaptureBackend.ProcessLoopback)
        {
            StopCaptureOnly();
            if (TryStartProcessLoopbackExclude() || TryStartProcessLoopbackInclude())
            {
                _lastCaptureUtc = DateTime.UtcNow;
                DiagnosticLogger.Info("Engine", "Process loopback capture restarted.");
                return;
            }
        }

        DiagnosticLogger.Error("Engine", "Capture could not be restarted.");
    }

    private bool TryRestartVirtualCableCapture()
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            var cableOutput = AudioDeviceSelector.FindVirtualCableOutput(enumerator);

            StopCaptureOnly();

            if (cableOutput != null)
            {
                _wasapiCapture = new WasapiCapture(cableOutput);
                _wasapiCapture.DataAvailable += OnCaptureData;
                _wasapiCapture.RecordingStopped += OnCaptureStopped;
                _captureFormat = WaveFormatHelper.Normalize(_wasapiCapture.WaveFormat);
                _wasapiCapture.StartRecording();
            }
            else
            {
                _legacyLoopback = new WasapiLoopbackCapture(_captureDevice!);
                _legacyLoopback.DataAvailable += OnCaptureData;
                _legacyLoopback.RecordingStopped += OnCaptureStopped;
                _captureFormat = WaveFormatHelper.Normalize(_legacyLoopback.WaveFormat);
                _legacyLoopback.StartRecording();
            }

            _lastCaptureUtc = DateTime.UtcNow;
            DiagnosticLogger.Info("Engine", "VB-Cable capture restarted.");
            return true;
        }
        catch (Exception ex)
        {
            DiagnosticLogger.Error("Engine", "VB-Cable capture restart failed", ex);
            return false;
        }
    }

    public void Dispose() => Stop();
}
