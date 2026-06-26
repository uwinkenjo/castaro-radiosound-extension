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

namespace RadioSound.UI;

public sealed class SplashForm : Form
{
    private readonly Image _logo;

    public SplashForm()
    {
        var logoPath = BrandingLogoGenerator.GetSplashLogoPath();
        _logo = File.Exists(logoPath)
            ? Image.FromFile(logoPath)
            : CreateFallbackImage();

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = Color.White;
        Padding = new Padding(24);
        ClientSize = new Size(_logo.Width + 48, _logo.Height + 48);

        var picture = new PictureBox
        {
            Image = _logo,
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.CenterImage,
            BackColor = Color.White
        };

        Controls.Add(picture);
    }

    private const int SplashDurationMs = 2500;

    public static void ShowSplash()
    {
        using var splash = new SplashForm();
        splash.Show();
        splash.Refresh();
        Application.DoEvents();

        var shownAt = Environment.TickCount64;
        while (Environment.TickCount64 - shownAt < SplashDurationMs)
        {
            Application.DoEvents();
            Thread.Sleep(15);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _logo.Dispose();

        base.Dispose(disposing);
    }

    private static Image CreateFallbackImage()
    {
        var bitmap = new Bitmap(420, 180);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.White);
        using var font = new Font("Segoe UI", 16f, FontStyle.Bold);
        using var brush = new SolidBrush(Color.FromArgb(38, 68, 118));
        graphics.DrawString("Castaro RadioSound Extension", font, brush, new PointF(24, 72));
        return bitmap;
    }
}
