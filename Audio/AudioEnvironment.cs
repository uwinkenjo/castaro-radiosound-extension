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

namespace RadioSound.Audio;

internal static class AudioEnvironment
{
    public static bool IsVirtualCable(string friendlyName)
    {
        var n = friendlyName.ToUpperInvariant();
        return n.Contains("CABLE") &&
               (n.Contains("VB-AUDIO") || n.Contains("VIRTUAL") || n.Contains("VOICEMEETER"));
    }

    public static bool HasVirtualCableInstalled(IEnumerable<(string Id, string Name)> devices) =>
        devices.Any(d => IsVirtualCable(d.Name));

    public static bool IsSingleDeviceSetup(IReadOnlyList<(string Id, string Name)> devices) => devices.Count <= 1;

    public static string BuildCaptureFailureMessage(
        MMDevice defaultDevice,
        IReadOnlyList<(string Id, string Name)> devices)
    {
        var lines = new List<string>
        {
            "Radio Sound cannot cleanly separate the original audio and radio effect on this system.",
            "",
            "The app cannot create a silent virtual output device itself - Windows requires an audio driver for that (e.g. VB-Audio Virtual Cable).",
            "",
            "What should work without a driver:",
            "- Process loopback captures music digitally",
            "- other programs are muted",
            "- only the processed sound goes to your output device",
            ""
        };

        if (AudioDeviceSelector.IsDisplayOrHdmiDevice(defaultDevice.FriendlyName))
        {
            lines.Add("Your default device is HDMI/Display Audio - Windows often cannot separate audio reliably there.");
            lines.Add("");
        }

        if (HasVirtualCableInstalled(devices))
        {
            lines.Add("VB-Cable: Windows default = CABLE Input (music), choose Radio Sound output in the tray -> Output Device (e.g. Samsung).");
        }
        else if (IsSingleDeviceSetup(devices))
        {
            lines.Add("Only one output device is active. Recommendation:");
            lines.Add("- Install VB-Audio Virtual Cable (free), or");
            lines.Add("- Use headphones/USB speakers as the Windows default output.");
        }
        else
        {
            lines.Add("Recommendation: route music and Radio Sound to a physical output device (not HDMI/monitor).");
        }

        return string.Join(Environment.NewLine, lines);
    }
}
