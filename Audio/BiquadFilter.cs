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

public sealed class BiquadFilter
{
    private double _b0, _b1, _b2, _a1, _a2;
    private double _z1, _z2;

    public void SetLowPass(float sampleRate, float frequency, float q = 0.707f)
    {
        var w0 = 2 * Math.PI * frequency / sampleRate;
        var cos = Math.Cos(w0);
        var sin = Math.Sin(w0);
        var alpha = sin / (2 * q);
        var b0 = (1 - cos) / 2;
        var b1 = 1 - cos;
        var b2 = (1 - cos) / 2;
        var a0 = 1 + alpha;
        var a1 = -2 * cos;
        var a2 = 1 - alpha;
        SetCoefficients(b0, b1, b2, a0, a1, a2);
    }

    public void SetHighPass(float sampleRate, float frequency, float q = 0.707f)
    {
        var w0 = 2 * Math.PI * frequency / sampleRate;
        var cos = Math.Cos(w0);
        var sin = Math.Sin(w0);
        var alpha = sin / (2 * q);
        var b0 = (1 + cos) / 2;
        var b1 = -(1 + cos);
        var b2 = (1 + cos) / 2;
        var a0 = 1 + alpha;
        var a1 = -2 * cos;
        var a2 = 1 - alpha;
        SetCoefficients(b0, b1, b2, a0, a1, a2);
    }

    public void SetHighShelf(float sampleRate, float frequency, float gainDb, float q = 0.707f)
    {
        var a = Math.Pow(10, gainDb / 40);
        var w0 = 2 * Math.PI * frequency / sampleRate;
        var cos = Math.Cos(w0);
        var sin = Math.Sin(w0);
        var alpha = sin / (2 * q);
        var b0 = a * ((a + 1) + (a - 1) * cos + 2 * Math.Sqrt(a) * alpha);
        var b1 = -2 * a * ((a - 1) + (a + 1) * cos);
        var b2 = a * ((a + 1) + (a - 1) * cos - 2 * Math.Sqrt(a) * alpha);
        var a0 = (a + 1) - (a - 1) * cos + 2 * Math.Sqrt(a) * alpha;
        var a1 = 2 * ((a - 1) - (a + 1) * cos);
        var a2 = (a + 1) - (a - 1) * cos - 2 * Math.Sqrt(a) * alpha;
        SetCoefficients(b0, b1, b2, a0, a1, a2);
    }

    public void SetLowShelf(float sampleRate, float frequency, float gainDb, float q = 0.707f)
    {
        var a = Math.Pow(10, gainDb / 40);
        var w0 = 2 * Math.PI * frequency / sampleRate;
        var cos = Math.Cos(w0);
        var sin = Math.Sin(w0);
        var alpha = sin / (2 * q);
        var b0 = a * ((a + 1) - (a - 1) * cos + 2 * Math.Sqrt(a) * alpha);
        var b1 = 2 * a * ((a - 1) - (a + 1) * cos);
        var b2 = a * ((a + 1) - (a - 1) * cos - 2 * Math.Sqrt(a) * alpha);
        var a0 = (a + 1) + (a - 1) * cos + 2 * Math.Sqrt(a) * alpha;
        var a1 = -2 * ((a - 1) + (a + 1) * cos);
        var a2 = (a + 1) + (a - 1) * cos - 2 * Math.Sqrt(a) * alpha;
        SetCoefficients(b0, b1, b2, a0, a1, a2);
    }

    public void SetPeaking(float sampleRate, float frequency, float gainDb, float q = 1f)
    {
        var a = Math.Pow(10, gainDb / 40);
        var w0 = 2 * Math.PI * frequency / sampleRate;
        var cos = Math.Cos(w0);
        var sin = Math.Sin(w0);
        var alpha = sin / (2 * q);
        var b0 = 1 + alpha * a;
        var b1 = -2 * cos;
        var b2 = 1 - alpha * a;
        var a0 = 1 + alpha / a;
        var a1 = -2 * cos;
        var a2 = 1 - alpha / a;
        SetCoefficients(b0, b1, b2, a0, a1, a2);
    }

    private void SetCoefficients(double b0, double b1, double b2, double a0, double a1, double a2)
    {
        _b0 = b0 / a0;
        _b1 = b1 / a0;
        _b2 = b2 / a0;
        _a1 = a1 / a0;
        _a2 = a2 / a0;
    }

    public float Process(float input)
    {
        var output = _b0 * input + _z1;
        _z1 = _b1 * input - _a1 * output + _z2;
        _z2 = _b2 * input - _a2 * output;
        return (float)output;
    }

    public void Reset()
    {
        _z1 = _z2 = 0;
    }
}
