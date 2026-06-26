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

using System.Collections.Concurrent;
using RadioSound.Services;

namespace RadioSound.Audio;

/// <summary>
/// Runs COM/WASAPI actions on a dedicated STA thread.
/// </summary>
internal static class AudioStaExecutor
{
    private static readonly Lazy<(Thread Thread, BlockingCollection<Action> Queue)> Worker = new(CreateWorker);

    public static void Post(Action action)
    {
        if (action == null) return;

        Worker.Value.Queue.Add(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                DiagnosticLogger.Error("AudioSta", "Action failed", ex);
            }
        });
    }

    private static (Thread, BlockingCollection<Action>) CreateWorker()
    {
        var queue = new BlockingCollection<Action>();
        var thread = new Thread(() =>
        {
            foreach (var action in queue.GetConsumingEnumerable())
                action();
        })
        {
            IsBackground = true,
            Name = "RadioSound.AudioSta"
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return (thread, queue);
    }
}
