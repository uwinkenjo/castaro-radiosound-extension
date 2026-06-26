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
using RadioSound.Services;

namespace RadioSound.Audio;

internal static class AudioSessionHelper
{
    public static IReadOnlyList<(int Pid, float Peak)> GetPlaybackSessionPids(MMDevice device, int excludePid)
    {
        var byPid = new Dictionary<int, float>();

        try
        {
            var sessions = device.AudioSessionManager.Sessions;
            for (var i = 0; i < sessions.Count; i++)
            {
                try
                {
                    var session = sessions[i];
                    var pid = (int)session.GetProcessID;
                    if (pid <= 0 || pid == excludePid)
                        continue;

                    var peak = 0f;
                    try
                    {
                        peak = session.AudioMeterInformation.MasterPeakValue;
                    }
                    catch
                    {
                        // Peak not available - still including session.
                    }

                    if (!byPid.TryGetValue(pid, out var existing) || peak > existing)
                        byPid[pid] = peak;
                }
                catch
                {
                    // Individual sessions may be locked.
                }
            }
        }
        catch (Exception ex)
        {
            DiagnosticLogger.Warn("SessionHelper", $"Failed to read sessions: {ex.Message}");
        }

        return byPid
            .OrderByDescending(x => x.Value)
            .ThenBy(x => x.Key)
            .Select(x => (x.Key, x.Value))
            .ToList();
    }
}
