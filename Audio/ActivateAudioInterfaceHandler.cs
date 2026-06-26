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

using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wasapi.CoreAudioApi.Interfaces;

namespace RadioSound.Audio;

[ComImport]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
[Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90")]
internal interface IAgileObject
{
}

[ComVisible(true)]
internal sealed class ActivateAudioInterfaceCompletionHandler :
    IActivateAudioInterfaceCompletionHandler,
    IAgileObject
{
    private readonly Action<AudioClient> _initialize;
    private readonly TaskCompletionSource<AudioClient> _tcs =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public ActivateAudioInterfaceCompletionHandler(Action<AudioClient> initialize) =>
        _initialize = initialize;

    public Task<AudioClient> Task => _tcs.Task;

    public void ActivateCompleted(IActivateAudioInterfaceAsyncOperation activateOperation)
    {
        try
        {
            activateOperation.GetActivateResult(out var hr, out var unk);
            if (hr != 0)
            {
                _tcs.TrySetException(Marshal.GetExceptionForHR(hr, new IntPtr(-1))!);
                return;
            }

            var audioClient = ComAudioClientFactory.CreateAudioClient(unk);
            _initialize(audioClient);
            _tcs.TrySetResult(audioClient);
        }
        catch (Exception ex)
        {
            _tcs.TrySetException(ex);
        }
        finally
        {
            Marshal.ReleaseComObject(activateOperation);
        }
    }

    public TaskAwaiter<AudioClient> GetAwaiter() => Task.GetAwaiter();
}
