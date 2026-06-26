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

public sealed class AppState
{
    public StationType ActiveStation { get; set; } = StationType.Off;
    public Dictionary<StationType, ProcessingSettings> Presets { get; set; } = new();
    public Dictionary<StationType, bool> FmEnabled { get; set; } = new();
    public float OutputGainDb { get; set; } = 0f;
    /// <summary>Windows device ID; null = automatic (current physical default device).</summary>
    public string? PlaybackDeviceId { get; set; }
    /// <summary>Last used physical output device (automatic mode).</summary>
    public string? LastPhysicalPlaybackDeviceId { get; set; }
}
