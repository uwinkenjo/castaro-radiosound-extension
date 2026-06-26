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

/// <summary>
/// Controls volume of other audio sessions on the default output.
/// </summary>
internal sealed class SessionSilencer : IDisposable
{
    private readonly List<SessionState> _saved = [];

    public int SilenceOtherSessions(MMDevice renderDevice, int ownProcessId) =>
        SetOtherSessionsVolume(renderDevice, ownProcessId, 0f, preservePids: null);

    public int SilenceOtherSessionsExcept(MMDevice renderDevice, int ownProcessId, params int[] preservePids) =>
        SetOtherSessionsVolume(renderDevice, ownProcessId, 0f, preservePids);

    public int DuckOtherSessions(MMDevice renderDevice, int ownProcessId, float volumeLevel = 0.04f) =>
        SetOtherSessionsVolume(renderDevice, ownProcessId, volumeLevel);

    public void Restore()
    {
        foreach (var state in _saved)
        {
            try
            {
                state.VolumeInterface.Volume = state.Volume;
            }
            catch
            {
                // ignore
            }
        }

        _saved.Clear();
    }

    private int SetOtherSessionsVolume(
        MMDevice renderDevice,
        int ownProcessId,
        float level,
        int[]? preservePids = null)
    {
        Restore();
        var preserve = preservePids is { Length: > 0 } ? new HashSet<int>(preservePids) : null;
        var changed = 0;
        var preserved = 0;
        var sessions = renderDevice.AudioSessionManager.Sessions;
        for (var i = 0; i < sessions.Count; i++)
        {
            try
            {
                var session = sessions[i];
                var pid = (int)session.GetProcessID;
                if (pid == 0 || pid == ownProcessId)
                    continue;

                if (preserve != null && preserve.Contains(pid))
                {
                    preserved++;
                    continue;
                }

                var volume = session.SimpleAudioVolume;
                _saved.Add(new SessionState(volume, volume.Volume));
                volume.Volume = Math.Clamp(level, 0f, 1f);
                changed++;
            }
            catch
            {
                // Individual sessions may be locked.
            }
        }

        DiagnosticLogger.Info("SessionSilencer",
            $"{changed} session(s) set to {level:P0}, {preserved} unchanged (excluding PID {ownProcessId})");

        return changed;
    }

    public void Dispose() => Restore();

    private sealed record SessionState(SimpleAudioVolume VolumeInterface, float Volume);
}
