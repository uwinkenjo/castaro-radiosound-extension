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

internal static class AudioDeviceSelector
{
    /// <summary>Windows default output device (multimedia role).</summary>
    public static MMDevice GetDefaultRenderDevice(MMDeviceEnumerator enumerator) =>
        enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);

    public static IReadOnlyList<(string Id, string Name)> ListRenderDevices()
    {
        using var enumerator = new MMDeviceEnumerator();
        return enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)
            .Select(d => (d.ID, d.FriendlyName))
            .ToList();
    }

    public static IReadOnlyList<(string Id, string Name)> ListPhysicalRenderDevices() =>
        ListRenderDevices().Where(d => !AudioEnvironment.IsVirtualCable(d.Name)).ToList();

    public static MMDevice? FindVirtualCableInput(
        MMDeviceEnumerator enumerator,
        IReadOnlyList<(string Id, string Name)> devices)
    {
        foreach (var (id, name) in devices)
        {
            if (!IsVirtualCableInput(name))
                continue;

            try
            {
                return enumerator.GetDevice(id);
            }
            catch
            {
                // Try next device.
            }
        }

        return null;
    }

    /// <summary>Capture endpoint of the virtual cable (recommended for VB-Audio).</summary>
    public static MMDevice? FindVirtualCableOutput(MMDeviceEnumerator enumerator)
    {
        foreach (var device in enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
        {
            if (!IsVirtualCableOutput(device.FriendlyName))
                continue;

            try
            {
                return device;
            }
            catch
            {
                // Try next device.
            }
        }

        return null;
    }

    public static bool IsVirtualCableInput(string friendlyName)
    {
        var n = friendlyName.ToUpperInvariant();
        return n.Contains("CABLE") && n.Contains("INPUT");
    }

    public static bool IsVirtualCableOutput(string friendlyName)
    {
        var n = friendlyName.ToUpperInvariant();
        return n.Contains("CABLE") && n.Contains("OUTPUT");
    }

    public static MMDevice ResolvePlaybackDevice(
        MMDeviceEnumerator enumerator,
        string? preferredDeviceId,
        IReadOnlyList<(string Id, string Name)> devices)
    {
        if (!string.IsNullOrWhiteSpace(preferredDeviceId))
        {
            try
            {
                var preferred = enumerator.GetDevice(preferredDeviceId);
                if (!AudioEnvironment.IsVirtualCable(preferred.FriendlyName))
                {
                    DefaultAudioRouter.RememberPhysicalDefault(preferred.ID);
                    return preferred;
                }

                DiagnosticLogger.Warn("Engine",
                    $"Selected output device is virtual ({preferred.FriendlyName}) - automatic selection.");
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Warn("Engine", $"Output device {preferredDeviceId} not available: {ex.Message}");
            }
        }

        var autoId = DefaultAudioRouter.ResolveAutoPhysicalDeviceId();
        if (!string.IsNullOrWhiteSpace(autoId))
        {
            try
            {
                return enumerator.GetDevice(autoId);
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Warn("Engine", $"Automatic output device {autoId} not available: {ex.Message}");
            }
        }

        foreach (var (id, name) in devices)
        {
            if (AudioEnvironment.IsVirtualCable(name))
                continue;

            try
            {
                var device = enumerator.GetDevice(id);
                DefaultAudioRouter.RememberPhysicalDefault(device.ID);
                return device;
            }
            catch
            {
                // Try next device.
            }
        }

        throw new InvalidOperationException(
            "No physical output device found. Choose one in the tray under Output Device.");
    }

    public static bool IsDisplayOrHdmiDevice(string friendlyName)
    {
        var n = friendlyName.ToUpperInvariant();
        return n.Contains("HD AUDIO DRIVER FOR DISPLAY")
               || n.Contains("DISPLAY AUDIO")
               || n.Contains("HDMI")
               || n.Contains("DISPLAYPORT")
               || n.Contains("NVIDIA HIGH DEFINITION AUDIO")
               || n.Contains("INTEL(R) DISPLAY")
               || (n.Contains("AMD") && n.Contains("DISPLAY"))
               || (n.Contains("SAMSUNG") && n.Contains("HD AUDIO"));
    }
}
