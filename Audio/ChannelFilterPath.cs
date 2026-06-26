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

internal sealed class ChannelFilterPath
{
    public readonly BiquadFilter Lp120 = new();
    public readonly BiquadFilter Hp120 = new();
    public readonly BiquadFilter Lp500 = new();
    public readonly BiquadFilter Hp500 = new();
    public readonly BiquadFilter Lp3k = new();
    public readonly BiquadFilter Hp3k = new();
    public readonly BiquadFilter Lp12k = new();
    public readonly BiquadFilter Hp12k = new();
    public readonly BiquadFilter PreEmphasis = new();
    public readonly BiquadFilter DeEmphasis = new();

    public void Reset()
    {
        Lp120.Reset();
        Hp120.Reset();
        Lp500.Reset();
        Hp500.Reset();
        Lp3k.Reset();
        Hp3k.Reset();
        Lp12k.Reset();
        Hp12k.Reset();
        PreEmphasis.Reset();
        DeEmphasis.Reset();
    }

    public void Configure(float sampleRate, float emphasisFreq, float emphasisGain)
    {
        Reset();
        Lp120.SetLowPass(sampleRate, 120);
        Hp120.SetHighPass(sampleRate, 120);
        Lp500.SetLowPass(sampleRate, 500);
        Hp500.SetHighPass(sampleRate, 500);
        Lp3k.SetLowPass(sampleRate, 3000);
        Hp3k.SetHighPass(sampleRate, 3000);
        Lp12k.SetLowPass(sampleRate, 12000);
        Hp12k.SetHighPass(sampleRate, 12000);
        PreEmphasis.SetHighShelf(sampleRate, emphasisFreq, emphasisGain);
        DeEmphasis.SetHighShelf(sampleRate, emphasisFreq, -emphasisGain);
    }

    public void SplitBands(float input, out float low, out float lowMid, out float mid, out float highMid, out float high)
    {
        low = Lp120.Process(input);
        var afterHp120 = Hp120.Process(input);
        lowMid = Lp500.Process(afterHp120);
        var afterHp500 = Hp500.Process(afterHp120);
        mid = Lp3k.Process(afterHp500);
        var afterHp3k = Hp3k.Process(afterHp500);
        highMid = Lp12k.Process(afterHp3k);
        high = Hp12k.Process(afterHp3k);
    }
}
