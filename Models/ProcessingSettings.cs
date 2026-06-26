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

namespace RadioSound.Models;



public sealed class ProcessingSettings

{

    public float AgcAttackMs { get; set; } = 280f;

    public float AgcReleaseMs { get; set; } = 3000f;

    public float AgcTargetDb { get; set; } = -12f;



    public float BandLowThresholdDb { get; set; } = -19f;

    public float BandLowMidThresholdDb { get; set; } = -15f;

    public float BandMidThresholdDb { get; set; } = -13f;

    public float BandHighMidThresholdDb { get; set; } = -12f;

    public float BandHighThresholdDb { get; set; } = -14f;



    public float BandLowRatio { get; set; } = 3f;

    public float BandLowMidRatio { get; set; } = 2.8f;

    public float BandMidRatio { get; set; } = 2.7f;

    public float BandHighMidRatio { get; set; } = 2.2f;

    public float BandHighRatio { get; set; } = 2f;



    public float BandAttackMs { get; set; } = 14f;

    public float BandReleaseMs { get; set; } = 170f;



    public float LimiterCeilingDb { get; set; } = -0.6f;

    public float LimiterAttackMs { get; set; } = 0.5f;

    public float LimiterReleaseMs { get; set; } = 100f;



    public float ClipperAmountDb { get; set; } = 0.9f;

    public bool ClipperHard { get; set; }



    public float StereoWidth { get; set; } = 1.12f;



    public bool FmPreEmphasis { get; set; }

    public float FmPreEmphasisUs { get; set; } = 50f;



    public ProcessingSettings Clone() => (ProcessingSettings)MemberwiseClone();

}
