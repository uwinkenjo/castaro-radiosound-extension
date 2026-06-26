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

using NAudio.Wave;

namespace RadioSound.Audio;

internal static class AudioSampleConverter
{
    public static float[] ToFloatInterleaved(WaveFormat format, byte[] buffer, int bytesRecorded) =>
        WaveFormatHelper.ToFloatSamples(format, buffer, bytesRecorded);

    public static float[] ResampleStereo(float[] interleaved, int fromRate, int toRate)
    {
        if (fromRate == toRate)
            return interleaved;

        var inFrames = interleaved.Length / 2;
        if (inFrames == 0) return [];

        var outFrames = Math.Max(1, (int)((long)inFrames * toRate / fromRate));
        var output = new float[outFrames * 2];
        var ratio = (double)(inFrames - 1) / Math.Max(outFrames - 1, 1);

        for (var i = 0; i < outFrames; i++)
        {
            var srcPos = i * ratio;
            var idx = (int)srcPos;
            var frac = (float)(srcPos - idx);
            var idx2 = Math.Min(idx + 1, inFrames - 1);
            var l = interleaved[idx * 2] * (1 - frac) + interleaved[idx2 * 2] * frac;
            var r = interleaved[idx * 2 + 1] * (1 - frac) + interleaved[idx2 * 2 + 1] * frac;
            output[i * 2] = l;
            output[i * 2 + 1] = r;
        }

        return output;
    }

    public static byte[] ToPlaybackBytes(WaveFormat playbackFormat, ReadOnlySpan<float> interleaved)
    {
        return WaveFormatHelper.ToBytes(playbackFormat, interleaved);
    }
}
