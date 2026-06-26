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

internal static class WaveFormatHelper
{
    private static readonly Guid KsdSubTypeIeeeFloat = new("00000003-0000-0010-8000-00aa00389b71");
    private static readonly Guid KsdSubTypePcm = new("00000001-0000-0010-8000-00aa00389b71");

    public static WaveFormat Normalize(WaveFormat format)
    {
        if (format.Encoding == WaveFormatEncoding.IeeeFloat)
            return WaveFormat.CreateIeeeFloatWaveFormat(format.SampleRate, format.Channels);

        if (format.Encoding == WaveFormatEncoding.Pcm)
            return new WaveFormat(format.SampleRate, format.BitsPerSample, format.Channels);

        if (format is WaveFormatExtensible ext)
        {
            if (ext.SubFormat == KsdSubTypeIeeeFloat)
                return WaveFormat.CreateIeeeFloatWaveFormat(format.SampleRate, format.Channels);

            if (ext.SubFormat == KsdSubTypePcm)
                return new WaveFormat(format.SampleRate, ext.BitsPerSample, format.Channels);
        }

        return WaveFormat.CreateIeeeFloatWaveFormat(format.SampleRate, Math.Min(format.Channels, (ushort)2));
    }

    public static WaveFormat CreatePlaybackFormat(WaveFormat captureFormat)
    {
        var normalized = Normalize(captureFormat);
        return WaveFormat.CreateIeeeFloatWaveFormat(normalized.SampleRate, 2);
    }

    public static float[] ToFloatSamples(WaveFormat format, byte[] buffer, int bytesRecorded)
    {
        format = Normalize(format);
        var channels = format.Channels;
        var frameSize = channels * format.BitsPerSample / 8;
        if (frameSize <= 0 || bytesRecorded < frameSize)
            return [];

        var frameCount = bytesRecorded / frameSize;

        if (format.Encoding == WaveFormatEncoding.IeeeFloat)
        {
            var sampleCount = bytesRecorded / sizeof(float);
            var samples = new float[sampleCount];
            Buffer.BlockCopy(buffer, 0, samples, 0, bytesRecorded);
            return DownmixToStereo(samples, channels, frameCount);
        }

        if (format.BitsPerSample == 16)
            return Pcm16ToStereo(buffer, frameCount, channels);

        if (format.BitsPerSample == 24)
            return Pcm24ToStereo(buffer, frameCount, channels);

        if (format.BitsPerSample == 32)
            return Pcm32ToStereo(buffer, frameCount, channels);

        throw new NotSupportedException(
            $"Audio format {format.Encoding} / {format.BitsPerSample} bit is not supported.");
    }

    public static byte[] ToBytes(WaveFormat format, ReadOnlySpan<float> interleaved)
    {
        format = Normalize(format);

        if (format.Encoding == WaveFormatEncoding.IeeeFloat)
        {
            var bytes = new byte[interleaved.Length * sizeof(float)];
            var arr = interleaved.ToArray();
            Buffer.BlockCopy(arr, 0, bytes, 0, bytes.Length);
            return bytes;
        }

        if (format.BitsPerSample == 16)
            return FloatToPcm16(interleaved);

        if (format.BitsPerSample == 24)
            return FloatToPcm24(interleaved);

        if (format.BitsPerSample == 32)
            return FloatToPcm32(interleaved);

        throw new NotSupportedException(
            $"Audio format {format.Encoding} / {format.BitsPerSample} bit is not supported.");
    }

    private static float[] DownmixToStereo(float[] samples, int channels, int frameCount)
    {
        if (channels == 2)
            return samples;

        var stereo = new float[frameCount * 2];
        for (var f = 0; f < frameCount; f++)
        {
            float sum = 0;
            for (var c = 0; c < channels; c++)
                sum += samples[f * channels + c];
            var mono = sum / channels;
            stereo[f * 2] = mono;
            stereo[f * 2 + 1] = mono;
        }

        return stereo;
    }

    private static float[] Pcm16ToStereo(byte[] buffer, int frameCount, int channels)
    {
        var stereo = new float[frameCount * 2];
        for (var f = 0; f < frameCount; f++)
        {
            float left = 0, right = 0;
            for (var c = 0; c < channels; c++)
            {
                var sample = BitConverter.ToInt16(buffer, f * channels * 2 + c * 2) / 32768f;
                if (c == 0) left = sample;
                else if (c == 1) right = sample;
                else
                {
                    left += sample;
                    right += sample;
                }
            }

            if (channels == 1)
                right = left;

            stereo[f * 2] = left;
            stereo[f * 2 + 1] = right;
        }

        return stereo;
    }

    private static float[] Pcm24ToStereo(byte[] buffer, int frameCount, int channels)
    {
        var stereo = new float[frameCount * 2];
        var frameSize = channels * 3;
        for (var f = 0; f < frameCount; f++)
        {
            float left = 0, right = 0;
            for (var c = 0; c < channels; c++)
            {
                var offset = f * frameSize + c * 3;
                var sample = ReadPcm24(buffer, offset) / 8388608f;
                if (c == 0) left = sample;
                else if (c == 1) right = sample;
                else
                {
                    left += sample;
                    right += sample;
                }
            }

            if (channels == 1)
                right = left;

            stereo[f * 2] = left;
            stereo[f * 2 + 1] = right;
        }

        return stereo;
    }

    private static float[] Pcm32ToStereo(byte[] buffer, int frameCount, int channels)
    {
        var stereo = new float[frameCount * 2];
        for (var f = 0; f < frameCount; f++)
        {
            float left = 0, right = 0;
            for (var c = 0; c < channels; c++)
            {
                var sample = BitConverter.ToInt32(buffer, (f * channels + c) * 4) / 2147483648f;
                if (c == 0) left = sample;
                else if (c == 1) right = sample;
                else
                {
                    left += sample;
                    right += sample;
                }
            }

            if (channels == 1)
                right = left;

            stereo[f * 2] = left;
            stereo[f * 2 + 1] = right;
        }

        return stereo;
    }

    private static int ReadPcm24(byte[] buffer, int offset)
    {
        var b0 = buffer[offset];
        var b1 = buffer[offset + 1];
        var b2 = buffer[offset + 2];
        var sample = b0 | (b1 << 8) | (b2 << 16);
        if ((sample & 0x800000) != 0)
            sample |= unchecked((int)0xFF000000);
        return sample;
    }

    private static byte[] FloatToPcm16(ReadOnlySpan<float> samples)
    {
        var bytes = new byte[samples.Length * sizeof(short)];
        for (var i = 0; i < samples.Length; i++)
        {
            var s = (short)Math.Clamp(samples[i] * 32767f, short.MinValue, short.MaxValue);
            BitConverter.TryWriteBytes(bytes.AsSpan(i * sizeof(short)), s);
        }

        return bytes;
    }

    private static byte[] FloatToPcm24(ReadOnlySpan<float> samples)
    {
        var bytes = new byte[samples.Length * 3];
        for (var i = 0; i < samples.Length; i++)
        {
            var s = (int)Math.Clamp(samples[i] * 8388607f, -8388608, 8388607);
            bytes[i * 3] = (byte)(s & 0xFF);
            bytes[i * 3 + 1] = (byte)((s >> 8) & 0xFF);
            bytes[i * 3 + 2] = (byte)((s >> 16) & 0xFF);
        }

        return bytes;
    }

    private static byte[] FloatToPcm32(ReadOnlySpan<float> samples)
    {
        var bytes = new byte[samples.Length * sizeof(int)];
        for (var i = 0; i < samples.Length; i++)
        {
            var s = (int)Math.Clamp(samples[i] * 2147483647f, int.MinValue, int.MaxValue);
            BitConverter.TryWriteBytes(bytes.AsSpan(i * sizeof(int)), s);
        }

        return bytes;
    }
}
