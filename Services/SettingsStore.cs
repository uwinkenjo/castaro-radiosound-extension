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

using System.Text.Json;
using System.Text.Json.Serialization;
using RadioSound.Models;
using RadioSound.Presets;

namespace RadioSound.Services;

public static class SettingsStore
{
    private static readonly string SettingsDirectory =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RadioSound");

    private static readonly string SettingsPath = Path.Combine(SettingsDirectory, "settings.json");

    public static AppState Load()
    {
        try
        {
            if (!File.Exists(SettingsPath))
                return CreateDefault();

            var json = File.ReadAllText(SettingsPath);
            var state = JsonSerializer.Deserialize<AppState>(json, JsonOptions());
            return Normalize(state ?? CreateDefault());
        }
        catch
        {
            return CreateDefault();
        }
    }

    public static void Save(AppState state)
    {
        Directory.CreateDirectory(SettingsDirectory);
        var json = JsonSerializer.Serialize(Normalize(state), JsonOptions());
        File.WriteAllText(SettingsPath, json);
    }

    private static AppState CreateDefault()
    {
        var state = new AppState { ActiveStation = StationType.Off };
        foreach (var station in PresetDefaults.EditableStations)
        {
            state.Presets[station] = PresetDefaults.For(station);
            state.FmEnabled[station] = false;
        }

        return state;
    }

    private static AppState Normalize(AppState state)
    {
        foreach (var station in PresetDefaults.EditableStations)
        {
            if (!state.Presets.ContainsKey(station))
                state.Presets[station] = PresetDefaults.For(station);
            if (!state.FmEnabled.ContainsKey(station))
                state.FmEnabled[station] = false;
        }

        return state;
    }

    private static JsonSerializerOptions JsonOptions() => new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };
}
