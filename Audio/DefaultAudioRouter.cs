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
using RadioSound.Models;
using RadioSound.Services;

namespace RadioSound.Audio;

internal static class DefaultAudioRouter
{
    internal enum ERole
    {
        eConsole = 0,
        eMultimedia = 1,
        eCommunications = 2
    }

    private static string? _lastKnownPhysicalDefaultId;

    public static void InitializeFromSettings()
    {
        _lastKnownPhysicalDefaultId = SettingsStore.Load().LastPhysicalPlaybackDeviceId;
    }

    public static string GetDefaultRenderDeviceId()
    {
        using var enumerator = new MMDeviceEnumerator();
        return AudioDeviceSelector.GetDefaultRenderDevice(enumerator).ID;
    }

    public static bool SetDefaultRenderDevice(string deviceId)
    {
        try
        {
            var policy = new PolicyConfigClient();
            policy.SetDefaultEndpoint(deviceId, ERole.eConsole);
            policy.SetDefaultEndpoint(deviceId, ERole.eMultimedia);
            policy.SetDefaultEndpoint(deviceId, ERole.eCommunications);

            var currentId = GetDefaultRenderDeviceId();
            if (!string.Equals(currentId, deviceId, StringComparison.OrdinalIgnoreCase))
            {
                DiagnosticLogger.Warn("DefaultAudioRouter",
                    $"Default device after switch still {DescribeId(currentId)} instead of {DescribeId(deviceId)}");
                return false;
            }

            DiagnosticLogger.Info("DefaultAudioRouter", $"Windows default set: {DescribeId(deviceId)}");
            return true;
        }
        catch (Exception ex)
        {
            DiagnosticLogger.Error("DefaultAudioRouter", $"Failed to set default device: {deviceId}", ex);
            return false;
        }
    }

    public static bool SwapDefaultRenderDevice(string targetDeviceId)
    {
        var currentId = GetDefaultRenderDeviceId();
        if (string.Equals(currentId, targetDeviceId, StringComparison.OrdinalIgnoreCase))
        {
            DiagnosticLogger.Info("DefaultAudioRouter", "Default device already correct, no switch needed.");
            return true;
        }

        DiagnosticLogger.Info("DefaultAudioRouter",
            $"Switching default device | Old={DescribeId(currentId)} | New={DescribeId(targetDeviceId)}");

        return SetDefaultRenderDevice(targetDeviceId);
    }

    public static void RememberCurrentPhysicalDefault(AppState? state = null)
    {
        try
        {
            RememberPhysicalDefault(GetDefaultRenderDeviceId(), state);
        }
        catch
        {
            // Device not readable - keeping stored ID.
        }
    }

    public static void RememberPhysicalDefault(string deviceId, AppState? state = null)
    {
        if (!IsPhysicalRenderDeviceId(deviceId))
            return;

        _lastKnownPhysicalDefaultId = deviceId;

        if (state != null)
        {
            if (string.Equals(state.LastPhysicalPlaybackDeviceId, deviceId, StringComparison.OrdinalIgnoreCase))
                return;

            state.LastPhysicalPlaybackDeviceId = deviceId;
            SettingsStore.Save(state);
        }
    }

    public static string? GetLastKnownPhysicalDefaultId() => _lastKnownPhysicalDefaultId;

    public static bool IsPhysicalRenderDeviceId(string deviceId)
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            var device = enumerator.GetDevice(deviceId);
            return !AudioEnvironment.IsVirtualCable(device.FriendlyName);
        }
        catch
        {
            return false;
        }
    }

    public static string? ResolveAutoPhysicalDeviceId()
    {
        if (!string.IsNullOrWhiteSpace(_lastKnownPhysicalDefaultId) &&
            IsPhysicalRenderDeviceId(_lastKnownPhysicalDefaultId))
        {
            return _lastKnownPhysicalDefaultId;
        }

        try
        {
            var currentId = GetDefaultRenderDeviceId();
            if (IsPhysicalRenderDeviceId(currentId))
            {
                RememberPhysicalDefault(currentId);
                return currentId;
            }
        }
        catch
        {
            // Continue with fallback.
        }

        return GetFirstPhysicalRenderDeviceId();
    }

    public static string? TryGetPhysicalDeviceId(string deviceId)
    {
        if (!IsPhysicalRenderDeviceId(deviceId))
            return null;

        RememberPhysicalDefault(deviceId);
        return deviceId;
    }

    public static string? ResolvePhysicalPlaybackDeviceId(string? preferredDeviceId)
    {
        if (!string.IsNullOrWhiteSpace(preferredDeviceId))
            return TryGetPhysicalDeviceId(preferredDeviceId);

        return ResolveAutoPhysicalDeviceId();
    }

    public static string? ResolveVirtualCableInputDeviceId()
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            var devices = AudioDeviceSelector.ListRenderDevices();
            return AudioDeviceSelector.FindVirtualCableInput(enumerator, devices)?.ID;
        }
        catch (Exception ex)
        {
            DiagnosticLogger.Warn("DefaultAudioRouter", $"Could not resolve CABLE Input: {ex.Message}");
            return null;
        }
    }

    public static bool RouteOriginalToPhysicalOutput(string? preferredPlaybackDeviceId)
    {
        var targetId = ResolvePhysicalPlaybackDeviceId(preferredPlaybackDeviceId);
        if (targetId == null)
            return false;

        return SwapDefaultRenderDevice(targetId);
    }

    public static bool RouteMusicToVirtualCable(AppState? state = null)
    {
        RememberCurrentPhysicalDefault(state);

        var cableInputId = ResolveVirtualCableInputDeviceId();
        if (cableInputId == null)
            return false;

        return SwapDefaultRenderDevice(cableInputId);
    }

    public static bool EnsureMusicRoutedToVirtualCable(AppState? state = null)
    {
        var cableInputId = ResolveVirtualCableInputDeviceId();
        if (cableInputId == null)
            return false;

        if (IsDefaultRenderDevice(cableInputId))
            return true;

        DiagnosticLogger.Warn("DefaultAudioRouter",
            "Windows default is no longer CABLE Input - restoring routing.");
        return RouteMusicToVirtualCable(state);
    }

    public static bool IsDefaultRenderDevice(string deviceId)
    {
        try
        {
            return string.Equals(GetDefaultRenderDeviceId(), deviceId, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public static bool IsVirtualCableRoutingAvailable()
    {
        using var enumerator = new MMDeviceEnumerator();
        var devices = AudioDeviceSelector.ListRenderDevices();
        return AudioDeviceSelector.FindVirtualCableInput(enumerator, devices) != null;
    }

    private static string? GetFirstPhysicalRenderDeviceId()
    {
        foreach (var (id, name) in AudioDeviceSelector.ListRenderDevices())
        {
            if (AudioEnvironment.IsVirtualCable(name))
                continue;

            if (IsPhysicalRenderDeviceId(id))
                return id;
        }

        return null;
    }

    private static string DescribeId(string deviceId)
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            return enumerator.GetDevice(deviceId).FriendlyName;
        }
        catch
        {
            return deviceId;
        }
    }

    [ComImport]
    [Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
    private class PolicyConfigClientComObject;

    private sealed class PolicyConfigClient
    {
        private readonly IPolicyConfig? _policyConfig;
        private readonly IPolicyConfigVista? _policyConfigVista;
        private readonly IPolicyConfig10? _policyConfig10;

        public PolicyConfigClient()
        {
            var com = new PolicyConfigClientComObject();
            _policyConfig = com as IPolicyConfig;
            if (_policyConfig != null)
                return;

            _policyConfigVista = com as IPolicyConfigVista;
            if (_policyConfigVista != null)
                return;

            _policyConfig10 = com as IPolicyConfig10;
            if (_policyConfig10 == null)
                throw new InvalidOperationException("Windows PolicyConfig API is not available.");
        }

        public void SetDefaultEndpoint(string deviceId, ERole role)
        {
            var hr = _policyConfig?.SetDefaultEndpoint(deviceId, role)
                     ?? _policyConfigVista?.SetDefaultEndpoint(deviceId, role)
                     ?? _policyConfig10!.SetDefaultEndpoint(deviceId, role);
            Marshal.ThrowExceptionForHR(hr);
        }
    }

    [Guid("f8679f50-850a-41cf-9c72-430f290290c8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat(string pszDeviceName, IntPtr ppFormat);
        [PreserveSig] int GetDeviceFormat(string pszDeviceName, bool bDefault, IntPtr ppFormat);
        [PreserveSig] int ResetDeviceFormat(string pszDeviceName);
        [PreserveSig] int SetDeviceFormat(string pszDeviceName, IntPtr pEndpointFormat, IntPtr mixFormat);
        [PreserveSig] int GetProcessingPeriod(string pszDeviceName, bool bDefault, IntPtr pmftDefaultPeriod, IntPtr pmftMinimumPeriod);
        [PreserveSig] int SetProcessingPeriod(string pszDeviceName, IntPtr pmftPeriod);
        [PreserveSig] int GetShareMode(string pszDeviceName, IntPtr pMode);
        [PreserveSig] int SetShareMode(string pszDeviceName, IntPtr mode);
        [PreserveSig] int GetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr key, IntPtr pv);
        [PreserveSig] int SetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr key, IntPtr pv);
        [PreserveSig] int SetDefaultEndpoint(string pszDeviceName, ERole role);
        [PreserveSig] int SetEndpointVisibility(string pszDeviceName, bool bVisible);
    }

    [Guid("568b9108-44bf-40b4-9006-86afe5b5a620")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfigVista
    {
        [PreserveSig] int GetMixFormat(string pszDeviceName, IntPtr ppFormat);
        [PreserveSig] int GetDeviceFormat(string pszDeviceName, bool bDefault, IntPtr ppFormat);
        [PreserveSig] int ResetDeviceFormat(string pszDeviceName);
        [PreserveSig] int SetDeviceFormat(string pszDeviceName, IntPtr pEndpointFormat, IntPtr mixFormat);
        [PreserveSig] int GetProcessingPeriod(string pszDeviceName, bool bDefault, IntPtr pmftDefaultPeriod, IntPtr pmftMinimumPeriod);
        [PreserveSig] int SetProcessingPeriod(string pszDeviceName, IntPtr pmftPeriod);
        [PreserveSig] int GetShareMode(string pszDeviceName, IntPtr pMode);
        [PreserveSig] int SetShareMode(string pszDeviceName, IntPtr mode);
        [PreserveSig] int GetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr key, IntPtr pv);
        [PreserveSig] int SetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr key, IntPtr pv);
        [PreserveSig] int SetDefaultEndpoint(string pszDeviceName, ERole role);
        [PreserveSig] int SetEndpointVisibility(string pszDeviceName, bool bVisible);
    }

    [Guid("00000000-0000-0000-c000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig10
    {
        [PreserveSig] int GetMixFormat(string pszDeviceName, IntPtr ppFormat);
        [PreserveSig] int GetDeviceFormat(string pszDeviceName, bool bDefault, IntPtr ppFormat);
        [PreserveSig] int ResetDeviceFormat(string pszDeviceName);
        [PreserveSig] int SetDeviceFormat(string pszDeviceName, IntPtr pEndpointFormat, IntPtr mixFormat);
        [PreserveSig] int GetProcessingPeriod(string pszDeviceName, bool bDefault, IntPtr pmftDefaultPeriod, IntPtr pmftMinimumPeriod);
        [PreserveSig] int SetProcessingPeriod(string pszDeviceName, IntPtr pmftPeriod);
        [PreserveSig] int GetShareMode(string pszDeviceName, IntPtr pMode);
        [PreserveSig] int SetShareMode(string pszDeviceName, IntPtr mode);
        [PreserveSig] int GetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr key, IntPtr pv);
        [PreserveSig] int SetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr key, IntPtr pv);
        [PreserveSig] int SetDefaultEndpoint(string pszDeviceName, ERole role);
        [PreserveSig] int SetEndpointVisibility(string pszDeviceName, bool bVisible);
    }
}
