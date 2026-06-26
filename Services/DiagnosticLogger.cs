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

using System.Text;

namespace RadioSound.Services;

internal static class DiagnosticLogger
{
    private static readonly object Lock = new();
    private static readonly string LogDirectory =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RadioSound", "logs");

    public static string LogFilePath =>
        Path.Combine(LogDirectory, $"radiosound-{DateTime.Now:yyyy-MM-dd}.log");

    public static void Info(string source, string message) => Write("INFO", source, message);

    public static void Warn(string source, string message) => Write("WARN", source, message);

    public static void Error(string source, string message, Exception? ex = null)
    {
        var details = ex == null ? message : $"{message}{Environment.NewLine}{FormatException(ex)}";
        Write("ERROR", source, details);
    }

    public static void Metric(string source, string message) => Write("METR", source, message);

    private static void Write(string level, string source, string message)
    {
        try
        {
            var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {source}: {message}";
            lock (Lock)
            {
                Directory.CreateDirectory(LogDirectory);
                File.AppendAllText(LogFilePath, line + Environment.NewLine, Encoding.UTF8);
            }
        }
        catch
        {
            // Logging must not block the app.
        }
    }

    private static string FormatException(Exception ex)
    {
        var builder = new StringBuilder();
        for (var current = ex; current != null; current = current.InnerException)
        {
            builder.AppendLine($"{current.GetType().Name}: {current.Message}");
            if (!string.IsNullOrWhiteSpace(current.StackTrace))
                builder.AppendLine(current.StackTrace);
        }

        return builder.ToString().TrimEnd();
    }
}
