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

using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using NAudio.Wave;
using RadioSound.Services;

namespace RadioSound.Audio;

internal sealed class ProcessLoopbackCapture : IDisposable
{
    private const int BufferFrameCount = 2000;
    private WasapiCaptureAdapter? _capture;

    public WaveFormat WaveFormat { get; private set; } = new();

    public event EventHandler<WaveInEventArgs>? DataAvailable;
    public event EventHandler<StoppedEventArgs>? RecordingStopped;

    public static bool IsSupported()
    {
        var v = Environment.OSVersion.Version;
        return v.Major > 10 || (v.Major == 10 && v.Build >= 20348);
    }

    public static Task<ProcessLoopbackCapture> CreateExcludingCurrentProcessAsync(WaveFormat captureFormat) =>
        CreateAsync(captureFormat, (uint)Environment.ProcessId, ProcessLoopbackMode.ExcludeTargetProcessTree);

    public static Task<ProcessLoopbackCapture> CreateIncludingProcessAsync(uint targetProcessId, WaveFormat captureFormat) =>
        CreateAsync(captureFormat, targetProcessId, ProcessLoopbackMode.IncludeTargetProcessTree);

    public static Task<ProcessLoopbackCapture> CreateAsync(
        WaveFormat captureFormat,
        uint targetProcessId,
        ProcessLoopbackMode mode)
    {
        var tcs = new TaskCompletionSource<ProcessLoopbackCapture>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                CoInitialize();
                tcs.SetResult(CreateOnStaThread(captureFormat, targetProcessId, mode));
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("ProcessLoopback", "Activation failed", ex);
                tcs.SetException(ex);
            }
            finally
            {
                CoUninitialize();
            }
        })
        {
            IsBackground = true,
            Name = "ProcessLoopbackActivate"
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return tcs.Task;
    }

    private static ProcessLoopbackCapture CreateOnStaThread(
        WaveFormat captureFormat,
        uint targetProcessId,
        ProcessLoopbackMode mode)
    {
        Exception? lastError = null;

        foreach (var activationGuid in new[] { ComAudioClientFactory.AudioClientGuid, ComAudioClientFactory.AudioClient2Guid })
        {
            try
            {
                return ActivateWithGuid(captureFormat, activationGuid, targetProcessId, mode);
            }
            catch (Exception ex)
            {
                lastError = ex;
                DiagnosticLogger.Warn("ProcessLoopback",
                    $"GUID {activationGuid} failed: {ex.Message}");
            }
        }

        throw new InvalidOperationException("Process loopback could not be activated.", lastError);
    }

    private static ProcessLoopbackCapture ActivateWithGuid(
        WaveFormat captureFormat,
        Guid activationGuid,
        uint targetProcessId,
        ProcessLoopbackMode mode)
    {
        var activationParams = new AudioClientActivationParams
        {
            ActivationType = AudioClientActivationType.ProcessLoopback,
            ProcessLoopbackParams = new AudioClientProcessLoopbackParams
            {
                TargetProcessId = targetProcessId,
                ProcessLoopbackMode = mode
            }
        };

        var blobHandle = GCHandle.Alloc(activationParams, GCHandleType.Pinned);
        try
        {
            var activateParams = new PropVariant
            {
                vt = (short)VarEnum.VT_BLOB,
                blobVal = new Blob
                {
                    Length = Marshal.SizeOf<AudioClientActivationParams>(),
                    Data = blobHandle.AddrOfPinnedObject()
                }
            };

            ProcessLoopbackCapture? capture = null;
            var handler = new ActivateAudioInterfaceCompletionHandler(audioClient =>
            {
                capture = new ProcessLoopbackCapture { WaveFormat = captureFormat };
                var adapter = new WasapiCaptureAdapter(audioClient, captureFormat, BufferFrameCount);
                adapter.InitializeDevice();
                capture._capture = adapter;
            });

            var propHandle = GCHandle.Alloc(activateParams, GCHandleType.Pinned);
            try
            {
                DiagnosticLogger.Info("ProcessLoopback",
                    $"ActivateAudioInterfaceAsync GUID={activationGuid} Format={captureFormat.SampleRate}Hz");

                ProcessLoopbackNative.ActivateAudioInterfaceAsync(
                    ProcessLoopbackNative.VirtualDevice,
                    activationGuid,
                    propHandle.AddrOfPinnedObject(),
                    handler,
                    out var activationOperation);

                handler.Task.GetAwaiter().GetResult();
                Marshal.ReleaseComObject(activationOperation);

                if (capture?._capture == null)
                    throw new InvalidOperationException("Process loopback adapter is missing.");

                capture._capture.OnDataAvailable += (_, e) => capture.DataAvailable?.Invoke(capture, e);
                capture._capture.OnRecordingStopped += (_, e) => capture.RecordingStopped?.Invoke(capture, e);

                DiagnosticLogger.Info("ProcessLoopback",
                    $"Initialisierung OK | GUID={activationGuid} | Mode={mode} | PID={targetProcessId}");

                return capture;
            }
            finally
            {
                propHandle.Free();
            }
        }
        finally
        {
            blobHandle.Free();
        }
    }

    public void StartRecording() => _capture?.StartRecording();

    public void StopRecording() => _capture?.StopRecording();

    public void Dispose() => _capture?.Dispose();

    [DllImport("ole32.dll")]
    private static extern int CoInitializeEx(IntPtr reserved, uint flags);

    [DllImport("ole32.dll")]
    private static extern void CoUninitialize();

    private static void CoInitialize() =>
        Marshal.ThrowExceptionForHR(CoInitializeEx(IntPtr.Zero, 2 /* COINIT_APARTMENTTHREADED */));

    private sealed class WasapiCaptureAdapter : IDisposable
    {
        private const long ReftimesPerSec = 10_000_000;
        private const long ReftimesPerMillisec = 10_000;
        private const int FallbackBufferFrames = 10_000;

        private readonly AudioClient _audioClient;
        private readonly WaveFormat _waveFormat;
        private readonly int _bufferFrameCount;
        private readonly int _audioBufferMillisecondsLength = 100;

        private readonly AudioClientStreamFlags _streamFlags =
            AudioClientStreamFlags.Loopback |
            AudioClientStreamFlags.AutoConvertPcm |
            AudioClientStreamFlags.SrcDefaultQuality;

        private byte[] _recordBuffer = [];
        private int _bytesPerFrame;
        private Thread? _captureThread;
        private EventWaitHandle? _frameEvent;
        private volatile CaptureState _state = CaptureState.Stopped;

        public event EventHandler<WaveInEventArgs>? OnDataAvailable;
        public event EventHandler<StoppedEventArgs>? OnRecordingStopped;

        public WasapiCaptureAdapter(AudioClient audioClient, WaveFormat waveFormat, int bufferFrameCount)
        {
            _audioClient = audioClient;
            _waveFormat = waveFormat;
            _bufferFrameCount = bufferFrameCount;
        }

        public void StartRecording()
        {
            if (_state != CaptureState.Stopped)
                throw new InvalidOperationException("Recording is already in progress.");

            _state = CaptureState.Starting;
            _captureThread = new Thread(CaptureThread) { IsBackground = true, Name = "ProcessLoopbackCapture" };
            _captureThread.Start();
        }

        public void InitializeDevice()
        {
            var duration = ReftimesPerMillisec * _audioBufferMillisecondsLength;
            var initialized = false;

            foreach (var streamFlags in new[]
            {
                AudioClientStreamFlags.EventCallback | _streamFlags,
                _streamFlags
            })
            {
                try
                {
                    _audioClient.Initialize(
                        AudioClientShareMode.Shared,
                        streamFlags,
                        duration,
                        0,
                        _waveFormat,
                        Guid.Empty);
                    initialized = true;

                    if ((streamFlags & AudioClientStreamFlags.EventCallback) != 0)
                    {
                        _frameEvent = new EventWaitHandle(false, EventResetMode.AutoReset);
                        _audioClient.SetEventHandle(_frameEvent.SafeWaitHandle.DangerousGetHandle());
                    }

                    DiagnosticLogger.Info("ProcessLoopback",
                        $"Initialize OK | Flags={streamFlags} | Format={_waveFormat.SampleRate}Hz");
                    break;
                }
                catch (Exception ex)
                {
                    _frameEvent?.Dispose();
                    _frameEvent = null;
                    DiagnosticLogger.Warn("ProcessLoopback",
                        $"Initialize with Flags={streamFlags} failed: {ex.Message}");
                }
            }

            if (!initialized)
                throw new InvalidOperationException("Process loopback initialize failed.");

            var bufferFrameCount = _audioClient.BufferSize;
            if (bufferFrameCount < 1)
                bufferFrameCount = _bufferFrameCount > 0 ? _bufferFrameCount : FallbackBufferFrames;

            _bytesPerFrame = _waveFormat.Channels * _waveFormat.BitsPerSample / 8;
            _recordBuffer = new byte[bufferFrameCount * _bytesPerFrame];
        }

        public void StopRecording()
        {
            if (_state != CaptureState.Stopped)
                _state = CaptureState.Stopping;
        }

        private void CaptureThread()
        {
            Exception? error = null;
            try
            {
                var captureClient = _audioClient.AudioCaptureClient;
                _audioClient.Start();
                _state = CaptureState.Capturing;

                var bufferFrameCount = _audioClient.BufferSize;
                if (bufferFrameCount < 1)
                    bufferFrameCount = FallbackBufferFrames;

                var actualDuration = (long)((double)ReftimesPerSec * bufferFrameCount / _waveFormat.SampleRate);
                var sleepMs = Math.Max(1, (int)(actualDuration / ReftimesPerMillisec / 2));
                var waitMs = (int)(3 * actualDuration / ReftimesPerMillisec);

                while (_state == CaptureState.Capturing)
                {
                    if (_frameEvent != null)
                        _frameEvent.WaitOne(waitMs);
                    else
                        Thread.Sleep(sleepMs);

                    if (_state != CaptureState.Capturing) break;
                    ReadPackets(captureClient);
                }

                _audioClient.Stop();
            }
            catch (Exception ex)
            {
                error = ex;
            }
            finally
            {
                _state = CaptureState.Stopped;
                OnRecordingStopped?.Invoke(this, new StoppedEventArgs(error));
            }
        }

        private void ReadPackets(AudioCaptureClient capture)
        {
            var packetSize = capture.GetNextPacketSize();
            var offset = 0;

            while (packetSize > 0)
            {
                var buffer = capture.GetBuffer(out var frames, out var flags);
                var bytes = frames * _bytesPerFrame;

                if (bytes <= 0)
                {
                    capture.ReleaseBuffer(frames);
                    packetSize = capture.GetNextPacketSize();
                    continue;
                }

                var spaceRemaining = Math.Max(0, _recordBuffer.Length - offset);
                if (spaceRemaining < bytes && offset > 0)
                {
                    OnDataAvailable?.Invoke(this, new WaveInEventArgs(_recordBuffer, offset));
                    offset = 0;
                }

                if (bytes > _recordBuffer.Length)
                    _recordBuffer = new byte[bytes];

                if ((flags & AudioClientBufferFlags.Silent) == AudioClientBufferFlags.Silent)
                    Array.Clear(_recordBuffer, offset, bytes);
                else
                    Marshal.Copy(buffer, _recordBuffer, offset, bytes);

                offset += bytes;
                capture.ReleaseBuffer(frames);
                packetSize = capture.GetNextPacketSize();
            }

            if (offset > 0)
                OnDataAvailable?.Invoke(this, new WaveInEventArgs(_recordBuffer, offset));
        }

        public void Dispose()
        {
            StopRecording();
            _captureThread?.Join(2000);
            _frameEvent?.Dispose();
            _audioClient.Dispose();
        }
    }
}
