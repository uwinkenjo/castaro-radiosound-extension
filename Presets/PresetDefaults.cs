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



namespace RadioSound.Presets;



public static class PresetDefaults

{

    public static ProcessingSettings For(StationType station) => station switch

    {

        StationType.Pop => new ProcessingSettings

        {

            AgcAttackMs = 220f,

            AgcReleaseMs = 2800f,

            AgcTargetDb = -11f,

            BandLowThresholdDb = -19f,

            BandLowMidThresholdDb = -15f,

            BandMidThresholdDb = -13f,

            BandHighMidThresholdDb = -12f,

            BandHighThresholdDb = -14f,

            BandLowRatio = 3f,

            BandLowMidRatio = 2.8f,

            BandMidRatio = 2.7f,

            BandHighMidRatio = 2.2f,

            BandHighRatio = 2f,

            BandAttackMs = 14f,

            BandReleaseMs = 170f,

            LimiterCeilingDb = -0.6f,

            LimiterAttackMs = 0.5f,

            ClipperAmountDb = 0.9f,

            ClipperHard = false,

            StereoWidth = 1.12f

        },

        StationType.Rock => new ProcessingSettings

        {

            AgcAttackMs = 280f,

            AgcReleaseMs = 2400f,

            AgcTargetDb = -12f,

            BandLowThresholdDb = -18f,

            BandLowMidThresholdDb = -15f,

            BandMidThresholdDb = -13f,

            BandHighMidThresholdDb = -13f,

            BandHighThresholdDb = -15f,

            BandLowRatio = 2.8f,

            BandLowMidRatio = 2.8f,

            BandMidRatio = 2.8f,

            BandHighMidRatio = 2.3f,

            BandHighRatio = 2.1f,

            BandAttackMs = 14f,

            BandReleaseMs = 160f,

            LimiterCeilingDb = -0.6f,

            LimiterAttackMs = 0.5f,

            ClipperAmountDb = 1.1f,

            StereoWidth = 1.12f

        },

        StationType.Classic => new ProcessingSettings

        {

            AgcAttackMs = 420f,

            AgcReleaseMs = 4000f,

            AgcTargetDb = -15f,

            BandLowThresholdDb = -22f,

            BandLowMidThresholdDb = -19f,

            BandMidThresholdDb = -17f,

            BandHighMidThresholdDb = -16f,

            BandHighThresholdDb = -17f,

            BandLowRatio = 2f,

            BandLowMidRatio = 2.1f,

            BandMidRatio = 2.2f,

            BandHighMidRatio = 1.9f,

            BandHighRatio = 1.8f,

            BandAttackMs = 16f,

            BandReleaseMs = 190f,

            LimiterCeilingDb = -0.8f,

            ClipperAmountDb = 0.5f,

            StereoWidth = 1.08f

        },

        StationType.Jazz => new ProcessingSettings

        {

            AgcAttackMs = 480f,

            AgcReleaseMs = 4600f,

            AgcTargetDb = -16f,

            BandLowThresholdDb = -24f,

            BandLowMidThresholdDb = -21f,

            BandMidThresholdDb = -19f,

            BandHighMidThresholdDb = -18f,

            BandHighThresholdDb = -19f,

            BandLowRatio = 1.8f,

            BandLowMidRatio = 1.9f,

            BandMidRatio = 2f,

            BandHighMidRatio = 1.8f,

            BandHighRatio = 1.7f,

            BandAttackMs = 18f,

            BandReleaseMs = 210f,

            LimiterCeilingDb = -1f,

            ClipperAmountDb = 0.35f,

            StereoWidth = 1.1f

        },

        StationType.Talk => new ProcessingSettings

        {

            AgcAttackMs = 200f,

            AgcReleaseMs = 2200f,

            AgcTargetDb = -11f,

            BandLowThresholdDb = -22f,

            BandLowMidThresholdDb = -14f,

            BandMidThresholdDb = -11f,

            BandHighMidThresholdDb = -11f,

            BandHighThresholdDb = -15f,

            BandLowRatio = 2f,

            BandLowMidRatio = 2.9f,

            BandMidRatio = 3.1f,

            BandHighMidRatio = 2.3f,

            BandHighRatio = 1.8f,

            BandAttackMs = 12f,

            BandReleaseMs = 150f,

            LimiterCeilingDb = -0.6f,

            ClipperAmountDb = 0.7f,

            StereoWidth = 1.03f

        },

        StationType.Electronic => new ProcessingSettings

        {

            AgcAttackMs = 240f,

            AgcReleaseMs = 2200f,

            AgcTargetDb = -11f,

            BandLowThresholdDb = -17f,

            BandLowMidThresholdDb = -15f,

            BandMidThresholdDb = -13f,

            BandHighMidThresholdDb = -12f,

            BandHighThresholdDb = -13f,

            BandLowRatio = 3.1f,

            BandLowMidRatio = 2.9f,

            BandMidRatio = 2.9f,

            BandHighMidRatio = 2.4f,

            BandHighRatio = 2.1f,

            BandAttackMs = 12f,

            BandReleaseMs = 150f,

            LimiterCeilingDb = -0.6f,

            ClipperAmountDb = 1.2f,

            StereoWidth = 1.16f

        },

        _ => new ProcessingSettings()

    };



    public static string DisplayName(StationType station) => station switch

    {

        StationType.Pop => "Pop",

        StationType.Rock => "Rock",

        StationType.Classic => "Classic",

        StationType.Jazz => "Jazz",

        StationType.Talk => "Talk",

        StationType.Electronic => "Electronic",

        StationType.Off => "Off",

        _ => station.ToString()

    };



    public static StationType[] EditableStations =>

    [

        StationType.Pop,

        StationType.Rock,

        StationType.Classic,

        StationType.Jazz,

        StationType.Talk,

        StationType.Electronic

    ];

}
