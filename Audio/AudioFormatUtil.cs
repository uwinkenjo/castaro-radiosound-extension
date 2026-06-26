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

using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace RadioSound.Audio;

internal static class AudioFormatUtil
{
    public static WaveFormat GetPlaybackFormat(MMDevice renderDevice)
    {
        try
        {
            return renderDevice.AudioClient.MixFormat.AsStandardWaveFormat();
        }
        catch
        {
            return WaveFormat.CreateIeeeFloatWaveFormat(48000, 2);
        }
    }

    public static float ComputeRms(ReadOnlySpan<float> interleaved)
    {
        if (interleaved.Length == 0) return 0f;
        double sum = 0;
        foreach (var s in interleaved)
            sum += s * s;
        return (float)Math.Sqrt(sum / interleaved.Length);
    }
}
