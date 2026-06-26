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

using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using RadioSound.Services;

namespace RadioSound.Audio;

internal static class ComAudioClientFactory
{
    internal static readonly Guid AudioClientGuid = new("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2");
    internal static readonly Guid AudioClient2Guid = new("726778CD-F60A-4eda-82DE-E47610CD78AA");

    public static AudioClient CreateAudioClient(object activated)
    {
        DiagnosticLogger.Info("COM", $"ActivateResult type: {activated?.GetType().FullName ?? "null"}");
        return new AudioClient(ResolveInterface(activated));
    }

    private static IAudioClient ResolveInterface(object activated)
    {
        if (activated is IAudioClient2 client2)
        {
            DiagnosticLogger.Info("COM", "Recognized directly as IAudioClient2");
            return client2;
        }

        if (activated is IAudioClient direct)
        {
            DiagnosticLogger.Info("COM", "Recognized directly as IAudioClient");
            return direct;
        }

        if (activated == null || !Marshal.IsComObject(activated))
            throw new InvalidCastException("No COM object returned from ActivateAudioInterfaceAsync.");

        Exception? last = null;
        var unk = Marshal.GetIUnknownForObject(activated);
        try
        {
            foreach (var (iid, name, type) in new (Guid Guid, string Name, Type Type)[]
            {
                (AudioClient2Guid, "IAudioClient2", typeof(IAudioClient2)),
                (AudioClientGuid, "IAudioClient", typeof(IAudioClient))
            })
            {
                var hr = Marshal.QueryInterface(unk, in iid, out var ptr);
                if (hr != 0 || ptr == IntPtr.Zero)
                {
                    DiagnosticLogger.Warn("COM", $"QueryInterface {name} HR=0x{hr:X8}");
                    continue;
                }

                try
                {
                    try
                    {
                        var client = (IAudioClient)Marshal.GetTypedObjectForIUnknown(ptr, type);
                        DiagnosticLogger.Info("COM", $"QueryInterface {name} OK (TypedObject)");
                        return client;
                    }
                    catch (Exception ex)
                    {
                        last = ex;
                        DiagnosticLogger.Warn("COM", $"TypedObject {name}: {ex.Message}");
                    }

                    var unique = Marshal.GetUniqueObjectForIUnknown(ptr);
                    if (unique is IAudioClient2 as2)
                    {
                        DiagnosticLogger.Info("COM", $"UniqueObject {name} as IAudioClient2");
                        return as2;
                    }

                    if (unique is IAudioClient as1)
                    {
                        DiagnosticLogger.Info("COM", $"UniqueObject {name} as IAudioClient");
                        return as1;
                    }
                }
                finally
                {
                    Marshal.Release(ptr);
                }
            }
        }
        finally
        {
            Marshal.Release(unk);
        }

        try
        {
            DiagnosticLogger.Info("COM", "Fallback cast to IAudioClient");
            return (IAudioClient)activated;
        }
        catch (Exception ex)
        {
            throw new InvalidCastException(
                "Could not create IAudioClient from the COM object.", ex);
        }
    }
}
