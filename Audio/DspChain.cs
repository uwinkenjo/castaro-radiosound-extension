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

using RadioSound.Models;

namespace RadioSound.Audio;

public sealed class DspChain : IDisposable
{
    private readonly ChannelFilterPath _left = new();
    private readonly ChannelFilterPath _right = new();
    private readonly BiquadFilter _leftMidTame = new();
    private readonly BiquadFilter _rightMidTame = new();
    private readonly BiquadFilter _leftAir = new();
    private readonly BiquadFilter _rightAir = new();

    private float _sampleRate = 48000f;
    private ProcessingSettings _settings = new();
    private bool _fmEnabled;

    private float _agcEnvelope;
    private float _agcGain = 1f;

    private readonly float[] _bandEnv = new float[5];
    private readonly float[] _bandGain = [1f, 1f, 1f, 1f, 1f];

    private float _limiterGain = 1f;
    private float _limiterEnvelope;

    private float _agcAttackCoeff;
    private float _agcEnvelopeReleaseCoeff;
    private float _agcGainAttackCoeff;
    private float _agcGainReleaseCoeff;
    private float _bandAttackCoeff;
    private float _bandReleaseCoeff;
    private float _limiterAttackCoeff;
    private float _limiterReleaseCoeff;

    private static readonly float[] BandMakeup = [1f, 0.98f, 0.96f, 1f, 1.02f];

    public void Configure(float sampleRate, ProcessingSettings settings, bool fmEnabled)
    {
        _sampleRate = sampleRate;
        _settings = settings.Clone();
        _fmEnabled = fmEnabled;

        var emphasisFreq = 2122f;
        var emphasisGain = _settings.FmPreEmphasisUs >= 60f ? 4f : 3.2f;
        _left.Configure(sampleRate, emphasisFreq, emphasisGain);
        _right.Configure(sampleRate, emphasisFreq, emphasisGain);

        _leftMidTame.Reset();
        _rightMidTame.Reset();
        _leftAir.Reset();
        _rightAir.Reset();
        _leftMidTame.SetPeaking(sampleRate, 1100f, -1.2f, 1.15f);
        _rightMidTame.SetPeaking(sampleRate, 1100f, -1.2f, 1.15f);
        _leftAir.SetHighShelf(sampleRate, 13000f, 0.5f, 0.65f);
        _rightAir.SetHighShelf(sampleRate, 13000f, 0.5f, 0.65f);

        _agcAttackCoeff = CoeffFromMs(settings.AgcAttackMs);
        var envelopeReleaseMs = Math.Clamp(settings.AgcReleaseMs * 0.2f, 240f, 750f);
        _agcEnvelopeReleaseCoeff = CoeffFromMs(envelopeReleaseMs);
        _agcGainAttackCoeff = CoeffFromMs(28f);
        var gainReleaseMs = Math.Clamp(settings.AgcReleaseMs * 0.42f, 480f, 1800f);
        _agcGainReleaseCoeff = CoeffFromMs(gainReleaseMs);
        _bandAttackCoeff = CoeffFromMs(settings.BandAttackMs);
        _bandReleaseCoeff = CoeffFromMs(settings.BandReleaseMs);
        _limiterAttackCoeff = CoeffFromMs(settings.LimiterAttackMs);
        _limiterReleaseCoeff = CoeffFromMs(settings.LimiterReleaseMs);

        ResetDynamics();
    }

    private void ResetDynamics()
    {
        _agcEnvelope = 0f;
        _agcGain = 1f;
        _limiterGain = 1f;
        _limiterEnvelope = 0f;
        Array.Clear(_bandEnv, 0, _bandEnv.Length);
        for (var i = 0; i < _bandGain.Length; i++)
            _bandGain[i] = 1f;
    }

    private float CoeffFromMs(float ms)
    {
        if (ms <= 0.01f) return 1f;
        return 1f - (float)Math.Exp(-1f / (_sampleRate * 0.001f * ms));
    }

    public void Process(ReadOnlySpan<float> interleaved, Span<float> output, float outputGainLinear)
    {
        var targetLinear = DbToLinear(_settings.AgcTargetDb);
        var ceiling = DbToLinear(_settings.LimiterCeilingDb);
        var clipDrive = DbToLinear(_settings.ClipperAmountDb);
        var thresholds = new[]
        {
            DbToLinear(_settings.BandLowThresholdDb),
            DbToLinear(_settings.BandLowMidThresholdDb),
            DbToLinear(_settings.BandMidThresholdDb),
            DbToLinear(_settings.BandHighMidThresholdDb),
            DbToLinear(_settings.BandHighThresholdDb)
        };
        var ratios = new[]
        {
            _settings.BandLowRatio,
            _settings.BandLowMidRatio,
            _settings.BandMidRatio,
            _settings.BandHighMidRatio,
            _settings.BandHighRatio
        };

        for (var i = 0; i < interleaved.Length; i += 2)
        {
            var left = interleaved[i];
            var right = interleaved[i + 1];

            if (_fmEnabled)
            {
                left = _left.PreEmphasis.Process(left);
                right = _right.PreEmphasis.Process(right);
            }

            var agcPeak = Math.Max(Math.Abs(left), Math.Abs(right));
            _agcEnvelope = agcPeak > _agcEnvelope
                ? _agcEnvelope + (agcPeak - _agcEnvelope) * _agcAttackCoeff
                : _agcEnvelope + (agcPeak - _agcEnvelope) * _agcEnvelopeReleaseCoeff;

            var desired = _agcEnvelope > 0.00005f ? targetLinear / _agcEnvelope : MathF.Min(_agcGain * 1.05f, 5.5f);
            desired = Math.Clamp(desired, 0.28f, 5.5f);

            if (desired > _agcGain)
                _agcGain += (desired - _agcGain) * _agcGainAttackCoeff;
            else
                _agcGain += (desired - _agcGain) * _agcGainReleaseCoeff;

            left *= _agcGain;
            right *= _agcGain;

            _left.SplitBands(left, out var low, out var lowMid, out var mid, out var highMid, out var high);
            _right.SplitBands(right, out var lowR, out var lowMidR, out var midR, out var highMidR, out var highR);

            var bandsL = new[] { low, lowMid, mid, highMid, high };
            var bandsR = new[] { lowR, lowMidR, midR, highMidR, highR };

            left = 0;
            right = 0;
            for (var b = 0; b < 5; b++)
            {
                var env = Math.Max(Math.Abs(bandsL[b]), Math.Abs(bandsR[b]));
                _bandEnv[b] = env > _bandEnv[b]
                    ? _bandEnv[b] + (env - _bandEnv[b]) * _bandAttackCoeff
                    : _bandEnv[b] + (env - _bandEnv[b]) * _bandReleaseCoeff;

                var gain = ComputeCompressorGain(_bandEnv[b], thresholds[b], ratios[b]);
                _bandGain[b] = gain;
                left += bandsL[b] * gain * BandMakeup[b];
                right += bandsR[b] * gain * BandMakeup[b];
            }

            left = _leftMidTame.Process(left);
            right = _rightMidTame.Process(right);

            ApplyStereoEnhancer(ref left, ref right, _settings.StereoWidth);

            var peak = Math.Max(Math.Abs(left), Math.Abs(right));
            _limiterEnvelope = peak > _limiterEnvelope
                ? _limiterEnvelope + (peak - _limiterEnvelope) * _limiterAttackCoeff
                : _limiterEnvelope + (peak - _limiterEnvelope) * _limiterReleaseCoeff;

            var limitGain = _limiterEnvelope > ceiling ? ceiling / _limiterEnvelope : 1f;
            _limiterGain = _limiterGain + (limitGain - _limiterGain) *
                (limitGain < _limiterGain ? _limiterAttackCoeff : _limiterReleaseCoeff);

            left *= _limiterGain;
            right *= _limiterGain;

            left = ApplyClipper(left, clipDrive);
            right = ApplyClipper(right, clipDrive);

            if (!_fmEnabled)
            {
                left = _leftAir.Process(left);
                right = _rightAir.Process(right);
            }

            if (_fmEnabled)
            {
                left = _left.DeEmphasis.Process(left);
                right = _right.DeEmphasis.Process(right);
            }

            left = Sanitize(left * outputGainLinear);
            right = Sanitize(right * outputGainLinear);
            output[i] = Math.Clamp(left, -1f, 1f);
            output[i + 1] = Math.Clamp(right, -1f, 1f);
        }
    }

    private static float ComputeCompressorGain(float envelope, float threshold, float ratio)
    {
        if (envelope <= threshold || ratio <= 1f)
            return 1f;

        const float kneeDb = 3f;
        var kneeStart = threshold * DbToLinear(-kneeDb);
        if (envelope <= kneeStart)
            return 1f;

        if (envelope < threshold)
        {
            var t = (envelope - kneeStart) / (threshold - kneeStart);
            var hardGain = threshold * MathF.Pow(envelope / threshold, 1f - 1f / ratio) / envelope;
            return 1f + t * (hardGain - 1f);
        }

        var over = envelope / threshold;
        var compressed = MathF.Pow(over, 1f - 1f / ratio);
        return threshold * compressed / envelope;
    }

    private float ApplyClipper(float sample, float drive)
    {
        if (drive <= 1f) return sample;
        if (_settings.ClipperHard)
            return Math.Clamp(sample * drive, -1f, 1f);

        return MathF.Tanh(sample * drive) / MathF.Tanh(drive);
    }

    private static void ApplyStereoEnhancer(ref float left, ref float right, float width)
    {
        var mid = (left + right) * 0.5f;
        var side = (left - right) * 0.5f * width;
        left = mid + side;
        right = mid - side;
    }

    private static float DbToLinear(float db) => MathF.Pow(10f, db / 20f);

    private static float Sanitize(float sample) =>
        float.IsFinite(sample) ? sample : 0f;

    public void Dispose()
    {
    }
}
