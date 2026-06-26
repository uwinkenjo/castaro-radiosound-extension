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

public sealed class InfoForm : Form
{
    private static readonly Color Accent = Color.FromArgb(245, 132, 45);
    private static readonly Color TitleColor = Color.FromArgb(38, 68, 118);
    private static readonly Color Muted = Color.FromArgb(96, 104, 112);

    public InfoForm()
    {
        Text = "Castaro RadioSound Extension";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(420, 300);
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);

        using (var sourceIcon = TrayIconFactory.Create(active: false))
            Icon = (Icon)sourceIcon.Clone();

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 88,
            BackColor = Color.FromArgb(252, 248, 243),
            Padding = new Padding(20, 16, 20, 12)
        };

        var title = new Label
        {
            Text = "Castaro RadioSound",
            Font = new Font("Segoe UI Semibold", 18f, FontStyle.Bold),
            ForeColor = TitleColor,
            AutoSize = true,
            Location = new Point(20, 14)
        };

        var tagline = new Label
        {
            Text = "RadioSound Extension",
            Font = new Font("Segoe UI", 10f, FontStyle.Italic),
            ForeColor = Accent,
            AutoSize = true,
            Location = new Point(22, 48)
        };

        var version = new Label
        {
            Text = GetVersionText(),
            Font = new Font("Segoe UI", 9f),
            ForeColor = Muted,
            AutoSize = true,
            Location = new Point(22, 68)
        };

        header.Controls.Add(title);
        header.Controls.Add(tagline);
        header.Controls.Add(version);

        var accentLine = new Panel
        {
            Dock = DockStyle.Top,
            Height = 3,
            BackColor = Accent
        };

        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 20, 24, 12),
            ColumnCount = 1,
            RowCount = 2
        };
        body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var copyright = new Label
        {
            Text = "\u00a9 2026 Udo Winkenjohann",
            Font = new Font("Segoe UI", 10f),
            ForeColor = TitleColor,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 14)
        };

        var disclaimer = new Label
        {
            Text = "Licensed under the GNU General Public License v3 (or later). See the LICENSE file for the full license text.",
            Font = new Font("Segoe UI", 9f),
            ForeColor = Muted,
            AutoSize = true,
            MaximumSize = new Size(372, 0),
            Margin = new Padding(0)
        };

        body.Controls.Add(copyright, 0, 0);
        body.Controls.Add(disclaimer, 0, 1);

        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 52,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(12, 8, 16, 12),
            BackColor = Color.FromArgb(248, 249, 250)
        };

        var okButton = new Button
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Width = 88,
            Height = 30
        };
        AcceptButton = okButton;
        footer.Controls.Add(okButton);

        Controls.Add(body);
        Controls.Add(footer);
        Controls.Add(accentLine);
        Controls.Add(header);
    }

    private static string GetVersionText()
    {
        var version = typeof(InfoForm).Assembly.GetName().Version;
        return version == null ? "Version 0.1" : $"Version {version.Major}.{version.Minor}";
    }
}
