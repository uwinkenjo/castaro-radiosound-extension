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

namespace RadioSound.Audio;

/// <summary>
/// Removes this app's own WASAPI playback from the loopback mix (compatibility mode).
/// Must use the same sample rate as capture/playback.
/// </summary>
internal sealed class PlaybackEchoCanceller
{
    private readonly int _delaySamples;
    private readonly float[] _ring;
    private int _writePos;
    private int _warmupSamples;

    public PlaybackEchoCanceller(int sampleRate, int delayMs = 220)
    {
        _delaySamples = Math.Max(sampleRate * delayMs / 1000, 1) * 2;
        _ring = new float[_delaySamples];
        _warmupSamples = _delaySamples;
    }

    public bool IsReady => _warmupSamples <= 0;

    public void PushPlayback(ReadOnlySpan<float> interleavedAtCaptureRate)
    {
        for (var i = 0; i < interleavedAtCaptureRate.Length; i++)
        {
            _ring[_writePos] = interleavedAtCaptureRate[i];
            _writePos = (_writePos + 1) % _ring.Length;
            if (_warmupSamples > 0)
                _warmupSamples--;
        }
    }

    public void SubtractFromCapture(Span<float> interleaved)
    {
        if (!IsReady)
            return;

        var readPos = (_writePos - _delaySamples + _ring.Length) % _ring.Length;
        for (var i = 0; i < interleaved.Length; i++)
        {
            var delayed = _ring[readPos];
            readPos = (readPos + 1) % _ring.Length;
            interleaved[i] = Math.Clamp(interleaved[i] - delayed, -1f, 1f);
        }
    }

    public void Reset()
    {
        Array.Clear(_ring);
        _writePos = 0;
        _warmupSamples = _delaySamples;
    }

    /// <summary>Fills the delay line so SubtractFromCapture takes effect immediately.</summary>
    public void PrimeWarmup()
    {
        PushPlayback(new float[_delaySamples]);
    }
}
