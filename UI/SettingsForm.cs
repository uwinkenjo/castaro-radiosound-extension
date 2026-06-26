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

using RadioSound.Models;
using RadioSound.Presets;
using RadioSound.Services;

namespace RadioSound.UI;

public sealed class SettingsForm : Form
{
    private readonly StationType _station;
    private readonly AppState _appState;
    private readonly Action<ProcessingSettings, bool> _onLiveUpdate;
    private ProcessingSettings _working;
    private readonly bool _initialFm;

    private readonly NumericUpDown _agcAttack = CreateNumeric(1, 2000, 1, 280);
    private readonly NumericUpDown _agcRelease = CreateNumeric(100, 10000, 10, 3200);
    private readonly NumericUpDown _agcTarget = CreateNumeric(-30, -6, 0.5m, -11);

    private readonly NumericUpDown _bandLowThr = CreateNumeric(-40, -6, 0.5m, -18);
    private readonly NumericUpDown _bandLowMidThr = CreateNumeric(-40, -6, 0.5m, -16);
    private readonly NumericUpDown _bandMidThr = CreateNumeric(-40, -6, 0.5m, -14);
    private readonly NumericUpDown _bandHighMidThr = CreateNumeric(-40, -6, 0.5m, -14);
    private readonly NumericUpDown _bandHighThr = CreateNumeric(-40, -6, 0.5m, -16);

    private readonly NumericUpDown _bandLowRatio = CreateNumeric(1, 10, 0.1m, 3);
    private readonly NumericUpDown _bandLowMidRatio = CreateNumeric(1, 10, 0.1m, 3.5m);
    private readonly NumericUpDown _bandMidRatio = CreateNumeric(1, 10, 0.1m, 4);
    private readonly NumericUpDown _bandHighMidRatio = CreateNumeric(1, 10, 0.1m, 3.5m);
    private readonly NumericUpDown _bandHighRatio = CreateNumeric(1, 10, 0.1m, 2.5m);
    private readonly NumericUpDown _bandAttack = CreateNumeric(1, 200, 1, 8);
    private readonly NumericUpDown _bandRelease = CreateNumeric(20, 1000, 5, 100);

    private readonly NumericUpDown _limitCeiling = CreateNumeric(-3, 0, 0.1m, -0.1m);
    private readonly NumericUpDown _limitAttack = CreateNumeric(0.1m, 20, 0.1m, 0.3m);
    private readonly NumericUpDown _clipAmount = CreateNumeric(0, 6, 0.1m, 2);
    private readonly CheckBox _clipHard = new() { Text = "Hard Clip", AutoSize = true };
    private readonly NumericUpDown _stereoWidth = CreateNumeric(0.8m, 1.8m, 0.02m, 1.3m);
    private readonly CheckBox _fmEnabled = new() { Text = "Pre-Emphasis / De-Emphasis (FM)", AutoSize = true };
    private readonly ComboBox _fmUs = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
    private readonly NumericUpDown _outputGain = CreateNumeric(-12, 12, 0.5m, 0);

    public SettingsForm(StationType station, AppState appState, Action<ProcessingSettings, bool>? onLiveUpdate = null)
    {
        _station = station;
        _appState = appState;
        _onLiveUpdate = onLiveUpdate ?? ((_, _) => { });
        _working = _appState.Presets[station].Clone();
        _initialFm = _appState.FmEnabled.GetValueOrDefault(station);

        Text = $"Settings - {PresetDefaults.DisplayName(station)}";
        Width = 560;
        Height = 620;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        _fmUs.Items.AddRange(["50 \u00b5s (EU)", "75 \u00b5s (US)"]);

        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(4, 4) };
        tabs.TabPages.Add(CreateAgcTab());
        tabs.TabPages.Add(CreateMultibandTab());
        tabs.TabPages.Add(CreateLimiterTab());
        tabs.TabPages.Add(CreateStereoTab());

        var bottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 58,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(12, 10, 12, 10),
            WrapContents = false
        };

        var saveBtn = CreateDialogButton("Save", DialogResult.OK);
        var cancelBtn = CreateDialogButton("Cancel", DialogResult.Cancel);
        var defaultBtn = CreateDialogButton("Default Settings");
        defaultBtn.Click += (_, _) => LoadValues(PresetDefaults.For(_station));

        saveBtn.Click += (_, _) =>
        {
            ApplyToWorking();
            _appState.Presets[_station] = _working.Clone();
            SettingsStore.Save(_appState);
            _onLiveUpdate(_working, _fmEnabled.Checked);
        };

        bottom.Controls.AddRange([saveBtn, cancelBtn, defaultBtn]);

        Controls.Add(tabs);
        Controls.Add(bottom);

        LoadValues(_working);
        _fmEnabled.Checked = _initialFm;

        void ValueChanged(object? _, EventArgs __)
        {
            ApplyToWorking();
            _appState.OutputGainDb = (float)_outputGain.Value;
            _onLiveUpdate(_working, _fmEnabled.Checked);
        }

        foreach (Control c in GetAllControls(this))
        {
            if (c is NumericUpDown or CheckBox or ComboBox)
                c.Validated += ValueChanged;
        }
    }

    private TabPage CreateAgcTab() =>
        CreateScrollableTabPage("AGC", layout =>
        {
            AddRow(layout, "Attack (ms)", _agcAttack);
            AddRow(layout, "Release (ms)", _agcRelease);
            AddRow(layout, "Target level (dB)", _agcTarget);
        });

    private TabPage CreateMultibandTab() =>
        CreateScrollableTabPage("Multiband", layout =>
        {
            AddRow(layout, "Low Threshold (dB)", _bandLowThr);
            AddRow(layout, "Low-Mid Threshold (dB)", _bandLowMidThr);
            AddRow(layout, "Mid Threshold (dB)", _bandMidThr);
            AddRow(layout, "High-Mid Threshold (dB)", _bandHighMidThr);
            AddRow(layout, "High Threshold (dB)", _bandHighThr);
            AddRow(layout, "Low Ratio", _bandLowRatio);
            AddRow(layout, "Low-Mid Ratio", _bandLowMidRatio);
            AddRow(layout, "Mid Ratio", _bandMidRatio);
            AddRow(layout, "High-Mid Ratio", _bandHighMidRatio);
            AddRow(layout, "High Ratio", _bandHighRatio);
            AddRow(layout, "Attack (ms)", _bandAttack);
            AddRow(layout, "Release (ms)", _bandRelease);
        });

    private TabPage CreateLimiterTab() =>
        CreateScrollableTabPage("Limiter / Clipper", layout =>
        {
            AddRow(layout, "Limiter Ceiling (dB)", _limitCeiling);
            AddRow(layout, "Limiter Attack (ms)", _limitAttack);
            AddRow(layout, "Clipper (dB)", _clipAmount);
            AddRow(layout, "Clipper mode", _clipHard);
        });

    private TabPage CreateStereoTab() =>
        CreateScrollableTabPage("Stereo / FM", layout =>
        {
            AddRow(layout, "Stereo width", _stereoWidth);
            AddRow(layout, "", _fmEnabled);
            AddRow(layout, "FM time constant", _fmUs);
            AddRow(layout, "Output gain (dB)", _outputGain);
        });

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (DialogResult == DialogResult.OK)
        {
            ApplyToWorking();
            _appState.Presets[_station] = _working.Clone();
            _appState.FmEnabled[_station] = _fmEnabled.Checked;
            _appState.OutputGainDb = (float)_outputGain.Value;
            SettingsStore.Save(_appState);
        }

        base.OnFormClosing(e);
    }

    private void LoadValues(ProcessingSettings s)
    {
        _agcAttack.Value = (decimal)s.AgcAttackMs;
        _agcRelease.Value = (decimal)s.AgcReleaseMs;
        _agcTarget.Value = (decimal)s.AgcTargetDb;
        _bandLowThr.Value = (decimal)s.BandLowThresholdDb;
        _bandLowMidThr.Value = (decimal)s.BandLowMidThresholdDb;
        _bandMidThr.Value = (decimal)s.BandMidThresholdDb;
        _bandHighMidThr.Value = (decimal)s.BandHighMidThresholdDb;
        _bandHighThr.Value = (decimal)s.BandHighThresholdDb;
        _bandLowRatio.Value = (decimal)s.BandLowRatio;
        _bandLowMidRatio.Value = (decimal)s.BandLowMidRatio;
        _bandMidRatio.Value = (decimal)s.BandMidRatio;
        _bandHighMidRatio.Value = (decimal)s.BandHighMidRatio;
        _bandHighRatio.Value = (decimal)s.BandHighRatio;
        _bandAttack.Value = (decimal)s.BandAttackMs;
        _bandRelease.Value = (decimal)s.BandReleaseMs;
        _limitCeiling.Value = (decimal)s.LimiterCeilingDb;
        _limitAttack.Value = (decimal)s.LimiterAttackMs;
        _clipAmount.Value = (decimal)s.ClipperAmountDb;
        _clipHard.Checked = s.ClipperHard;
        _stereoWidth.Value = (decimal)s.StereoWidth;
        _fmUs.SelectedIndex = s.FmPreEmphasisUs >= 60f ? 1 : 0;
        _outputGain.Value = (decimal)_appState.OutputGainDb;
    }

    private void ApplyToWorking()
    {
        _working.AgcAttackMs = (float)_agcAttack.Value;
        _working.AgcReleaseMs = (float)_agcRelease.Value;
        _working.AgcTargetDb = (float)_agcTarget.Value;
        _working.BandLowThresholdDb = (float)_bandLowThr.Value;
        _working.BandLowMidThresholdDb = (float)_bandLowMidThr.Value;
        _working.BandMidThresholdDb = (float)_bandMidThr.Value;
        _working.BandHighMidThresholdDb = (float)_bandHighMidThr.Value;
        _working.BandHighThresholdDb = (float)_bandHighThr.Value;
        _working.BandLowRatio = (float)_bandLowRatio.Value;
        _working.BandLowMidRatio = (float)_bandLowMidRatio.Value;
        _working.BandMidRatio = (float)_bandMidRatio.Value;
        _working.BandHighMidRatio = (float)_bandHighMidRatio.Value;
        _working.BandHighRatio = (float)_bandHighRatio.Value;
        _working.BandAttackMs = (float)_bandAttack.Value;
        _working.BandReleaseMs = (float)_bandRelease.Value;
        _working.LimiterCeilingDb = (float)_limitCeiling.Value;
        _working.LimiterAttackMs = (float)_limitAttack.Value;
        _working.ClipperAmountDb = (float)_clipAmount.Value;
        _working.ClipperHard = _clipHard.Checked;
        _working.StereoWidth = (float)_stereoWidth.Value;
        _working.FmPreEmphasis = _fmEnabled.Checked;
        _working.FmPreEmphasisUs = _fmUs.SelectedIndex == 1 ? 75f : 50f;
    }

    private static TabPage CreateScrollableTabPage(string title, Action<TableLayoutPanel> build)
    {
        var page = new TabPage(title);
        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(0, 0, 0, 8)
        };

        var layout = CreateFormLayout();
        build(layout);
        BindScrollableLayout(scroll, layout);
        page.Controls.Add(scroll);
        return page;
    }

    private static void BindScrollableLayout(Panel scroll, TableLayoutPanel layout)
    {
        scroll.Controls.Add(layout);

        void UpdateLayoutWidth()
        {
            var width = scroll.ClientSize.Width;
            if (width <= 0)
                return;

            if (scroll.VerticalScroll.Visible)
                width -= SystemInformation.VerticalScrollBarWidth;

            layout.Width = Math.Max(width, 320);
        }

        scroll.Resize += (_, _) => UpdateLayoutWidth();
        scroll.HandleCreated += (_, _) => UpdateLayoutWidth();
        layout.Layout += (_, _) => UpdateLayoutWidth();
    }

    private static TableLayoutPanel CreateFormLayout()
    {
        return new TableLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Dock = DockStyle.Top,
            GrowStyle = TableLayoutPanelGrowStyle.AddRows,
            Padding = new Padding(12, 8, 12, 12),
            ColumnStyles =
            {
                new ColumnStyle(SizeType.Percent, 45),
                new ColumnStyle(SizeType.Percent, 55)
            }
        };
    }

    private static void AddRow(TableLayoutPanel layout, string label, Control control)
    {
        var row = layout.RowCount;
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        control.Margin = new Padding(0, 3, 0, 3);
        control.Anchor = AnchorStyles.Left;

        if (!string.IsNullOrEmpty(label))
        {
            layout.Controls.Add(new Label
            {
                Text = label,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 6, 8, 6)
            }, 0, row);
            layout.Controls.Add(control, 1, row);
        }
        else
        {
            layout.Controls.Add(control, 0, row);
            layout.SetColumnSpan(control, 2);
        }

        layout.RowCount++;
    }

    private static Button CreateDialogButton(string text, DialogResult dialogResult = DialogResult.None)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(96, 32),
            Padding = new Padding(12, 4, 12, 4),
            Margin = new Padding(6, 0, 0, 0),
            DialogResult = dialogResult
        };
        return button;
    }

    private static NumericUpDown CreateNumeric(decimal min, decimal max, decimal step, decimal value) =>
        new()
        {
            Minimum = min,
            Maximum = max,
            Increment = step,
            DecimalPlaces = step < 1 ? 1 : 0,
            Value = value,
            Width = 120
        };

    private static IEnumerable<Control> GetAllControls(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;
            foreach (var nested in GetAllControls(child))
                yield return nested;
        }
    }

}
