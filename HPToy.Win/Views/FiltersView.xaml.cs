using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using HPToy.Core.Objects;
using HPToy.Win.Helpers;
using HPToy.Win.Services;
using static HPToy.Core.Objects.Biquad.BiquadParam.Type;

namespace HPToy.Win.Views;

public partial class FiltersView : UserControl, ILocalizableView
{
    private bool _updating;
    private bool _graphZoomed;

    private static (string Label, byte Value)[] GetFilterTypes() => new[]
    {
        (UiText.FilterOff, BIQUAD_OFF),
        (UiText.FilterHighPass, BIQUAD_HIGHPASS),
        (UiText.FilterLowPass, BIQUAD_LOWPASS),
        (UiText.FilterParametric, BIQUAD_PARAMETRIC),
        (UiText.FilterAllPass, BIQUAD_ALLPASS),
        (UiText.FilterBandPass, BIQUAD_BANDPASS),
        ("LowShelf (LSC)", BIQUAD_LOWSHELF),
        ("HighShelf (HSC)", BIQUAD_HIGHSHELF)
    };

    public FiltersView()
    {
        _updating = true;
        InitializeComponent();
        _updating = false;
        HPToyAppService.Instance.DeviceChanged += Refresh;
        Loaded += (_, _) => { ApplyLanguage(); Refresh(); };
    }

    public void ApplyLanguage()
    {
        _updating = true;
        PeqBypassCheck.Content = UiText.PeqBypass;
        EnabledCheck.Content = UiText.Enabled;
        FreqTitleLabel.Text = UiText.FrequencyHz;
        QTitleLabel.Text = UiText.QFactor;
        DbTitleLabel.Text = UiText.GainDb;
        AddLpBtn.Content = UiText.AddLp;
        AddHpBtn.Content = UiText.AddHp;
        RemoveFilterBtn.Content = UiText.RemoveFilter;

        var biquadIdx = BiquadCombo.SelectedIndex;
        BiquadCombo.Items.Clear();
        for (var i = 0; i < 7; i++)
            BiquadCombo.Items.Add(UiText.BiquadN(i + 1));
         BiquadCombo.SelectedIndex = (biquadIdx >= 0 && biquadIdx < 7) ? biquadIdx : 0;   // ★ 初回は 0 (1番目) を選択

        var typeIdx = TypeCombo.SelectedIndex;
        TypeCombo.Items.Clear();
        foreach (var t in GetFilterTypes())
            TypeCombo.Items.Add(t.Label);
        if (typeIdx >= 0 && typeIdx < TypeCombo.Items.Count) TypeCombo.SelectedIndex = typeIdx;

        _updating = false;
    }

    public void Refresh()
      {
        _updating = true;
        try
        {
            var filters = HPToyAppService.Instance.Device.GetActivePreset().Filters;
            PeqBypassCheck.IsChecked = !filters.IsPEQEnabled();
            LoadBiquad(filters);
        }
        finally
        {
            _updating = false;
        }
    }

    private void LoadBiquad(Filters filters)
    {
        bool prevUpdating = _updating;
        _updating = true;
        try
        {
            var idx = (byte)BiquadCombo.SelectedIndex;
            filters.SetActiveBiquadIndex(idx);
            var b = filters.GetActiveBiquad();
            if (b == null) return;
            var p = b.GetParams();
            var types = GetFilterTypes();
            EnabledCheck.IsChecked = b.IsEnabled();

            var typeIdx = Array.FindIndex(types, t => t.Value == p.GetTypeValue());
            if (typeIdx < 0)
                typeIdx = Array.FindIndex(types, t => t.Value == BIQUAD_OFF);
            TypeCombo.SelectedIndex = typeIdx;

            var freq = p.GetFreq();
            FreqSlider.Value = freq;
            FreqLabel.Text = $"{freq} Hz";

            var q = p.GetQFac();
            if (float.IsNaN(q) || float.IsInfinity(q)) q = 1.41f;
            QSlider.Value = q;
            QLabel.Text = $"{q:F2}";

            var db = p.GetDbVolume();
            if (float.IsNaN(db) || float.IsInfinity(db)) db = 0.0f;
            DbSlider.Value = db;
            DbLabel.Text = $"{(Math.Abs(db) < 0.05f ? 0f : db):F1} dB";
            UpdateFreqResponseGraph();
        }
        finally
        {
            _updating = prevUpdating;
        }
    }

    private Biquad? ActiveBiquad() =>
        HPToyAppService.Instance.Device.GetActivePreset().Filters.GetActiveBiquad();

    private void BiquadCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updating) return;
        LoadBiquad(HPToyAppService.Instance.Device.GetActivePreset().Filters);
    }

    private async void PeqBypass_Changed(object sender, RoutedEventArgs e)
    {
        if (_updating) return;
        var filters = HPToyAppService.Instance.Device.GetActivePreset().Filters;
        filters.SetPEQEnabled(PeqBypassCheck.IsChecked != true);
        await HPToyAppService.Instance.RunWithAutoMuteAsync(() => filters.SendBypassToggleToPeripheral());
        _updating = true;
        LoadBiquad(filters);
        _updating = false;
    }

    private async void Enabled_Changed(object sender, RoutedEventArgs e)
    {
        if (_updating) return;
        var b = ActiveBiquad();
        if (b == null) return;
        b.SetEnabled(EnabledCheck.IsChecked == true);
        UpdateFreqResponseGraph();
        if (HPToyAppService.Instance.Device.GetActivePreset().Filters.IsPEQEnabled()) await HPToyAppService.Instance.RunWithAutoMuteAsync(() => b.SendToPeripheral(true));
    }

    private async void TypeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updating || TypeCombo.SelectedIndex < 0) return;
        var b = ActiveBiquad();
        if (b == null) return;
        b.GetParams().SetTypeValue(GetFilterTypes()[TypeCombo.SelectedIndex].Value);
        if (HPToyAppService.Instance.Device.GetActivePreset().Filters.IsPEQEnabled()) await HPToyAppService.Instance.RunWithAutoMuteAsync(() => b.SendToPeripheral(true));
        LoadBiquad(HPToyAppService.Instance.Device.GetActivePreset().Filters);
    }

    private void FreqSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updating) return;
        var b = ActiveBiquad();
        if (b == null) return;
        b.GetParams().SetFreq((short)FreqSlider.Value);
        FreqLabel.Text = $"{b.GetParams().GetFreq()} Hz";
        UpdateFreqResponseGraph();
        if (HPToyAppService.Instance.Device.GetActivePreset().Filters.IsPEQEnabled()) b.SendToPeripheral(false);
    }

    private void QSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updating) return;
        var b = ActiveBiquad();
        if (b == null) return;
        b.GetParams().SetQFac((float)QSlider.Value);
        QLabel.Text = $"{b.GetParams().GetQFac():F2}";
        UpdateFreqResponseGraph();
        if (HPToyAppService.Instance.Device.GetActivePreset().Filters.IsPEQEnabled()) b.SendToPeripheral(false);
    }

    private void DbSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updating) return;
        var b = ActiveBiquad();
        if (b == null) return;
        b.GetParams().SetDbVolume((float)DbSlider.Value);
        var curDb = b.GetParams().GetDbVolume(); DbLabel.Text = $"{(Math.Abs(curDb) < 0.05f ? 0f : curDb):F1} dB";
        UpdateFreqResponseGraph();
        if (HPToyAppService.Instance.Device.GetActivePreset().Filters.IsPEQEnabled()) b.SendToPeripheral(false);
    }

    private void AddLp_Click(object sender, RoutedEventArgs e)
    {
        HPToyAppService.Instance.Device.GetActivePreset().Filters.UpOrderFor(BIQUAD_LOWPASS);
        Refresh();
    }

    private void AddHp_Click(object sender, RoutedEventArgs e)
    {
        HPToyAppService.Instance.Device.GetActivePreset().Filters.UpOrderFor(BIQUAD_HIGHPASS);
        Refresh();
    }

    private void RemoveFilter_Click(object sender, RoutedEventArgs e)
    {
        var b = ActiveBiquad();
        if (b == null) return;
        var type = b.GetParams().GetTypeValue();
        if (type == BIQUAD_LOWPASS || type == BIQUAD_HIGHPASS)
            HPToyAppService.Instance.Device.GetActivePreset().Filters.DownOrderFor(type);
        Refresh();
    }

    private void ImportEq_Click(object sender, RoutedEventArgs e)
    {
        string initialText = "";

        var dlg = new Window
        {
            Title = "Import Equalizer APO / Squiglink / AutoEQ",
            Width = 500,
            Height = 360,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Window.GetWindow(this),
            ResizeMode = ResizeMode.CanResize
        };

        var root = new Grid { Margin = new Thickness(12) };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var hint = new TextBlock
        {
            Text = "Paste Equalizer APO / Squiglink PEQ text below (up to 7 bands will be imported):",
            Margin = new Thickness(0, 0, 0, 8),
            TextWrapping = TextWrapping.Wrap
        };
        Grid.SetRow(hint, 0);

        var textBox = new TextBox
        {
            Text = initialText,
            AcceptsReturn = true,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            FontFamily = new System.Windows.Media.FontFamily("Consolas"),
            FontSize = 12
        };
        Grid.SetRow(textBox, 1);

        var btnPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 10, 0, 0)
        };
        Grid.SetRow(btnPanel, 2);

        var loadFileBtn = new Button { Content = "Load .txt...", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 8, 0) };
        loadFileBtn.Click += (_, _) =>
        {
            var ofd = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "EQ Text Files (*.txt)|*.txt|All Files (*.*)|*.*"
            };
            if (ofd.ShowDialog(dlg) == true)
                textBox.Text = File.ReadAllText(ofd.FileName);
        };

        var applyBtn = new Button { Content = "Apply", IsDefault = true, Padding = new Thickness(14, 4, 14, 4), Margin = new Thickness(0, 0, 8, 0) };
        applyBtn.Click += (_, _) =>
        {
            dlg.DialogResult = true;
            dlg.Close();
        };

        var cancelBtn = new Button { Content = "Cancel", IsCancel = true, Padding = new Thickness(10, 4, 10, 4) };

        btnPanel.Children.Add(loadFileBtn);
        btnPanel.Children.Add(applyBtn);
        btnPanel.Children.Add(cancelBtn);

        root.Children.Add(hint);
        root.Children.Add(textBox);
        root.Children.Add(btnPanel);
        dlg.Content = root;
        dlg.Loaded += (_, _) => textBox.Focus();

        if (dlg.ShowDialog() != true) return;

        ApplyApoEqText(textBox.Text);
    }

    private async void ApplyApoEqText(string rawText)
    {
        if (string.IsNullOrWhiteSpace(rawText)) return;

        float? preampDb = null;
        var preampMatch = Regex.Match(rawText, @"Preamp:\s*([+-]?\d+(?:\.\d+)?)\s*dB", RegexOptions.IgnoreCase);
        if (preampMatch.Success && float.TryParse(preampMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float pVal))
            preampDb = pVal;

        var parsed = new List<(bool Enabled, byte Type, short Freq, float Gain, float Q)>();
        var filterRegex = new Regex(
            @"Filter\s*\d*\s*:\s*(ON|OFF)\s+([A-Z]+)\s+Fc\s+(\d+(?:\.\d+)?)\s*Hz(?:\s+Gain\s+([+-]?\d+(?:\.\d+)?)\s*dB)?(?:\s+Q\s+(\d+(?:\.\d+)?))?",
            RegexOptions.IgnoreCase);

        foreach (Match m in filterRegex.Matches(rawText))
        {
            bool enabled = m.Groups[1].Value.Equals("ON", StringComparison.OrdinalIgnoreCase);
            string kind = m.Groups[2].Value.ToUpperInvariant();
            byte bType = kind switch
            {
                "PK" or "PEQ" => BIQUAD_PARAMETRIC,
                "LSC" or "LS" or "LOWSHELF" => BIQUAD_LOWSHELF,
                "HSC" or "HS" or "HIGHSHELF" => BIQUAD_HIGHSHELF,
                "LP" or "LPQ" or "LOWPASS" => BIQUAD_LOWPASS,
                "HP" or "HPQ" or "HIGHPASS" => BIQUAD_HIGHPASS,
                _ => BIQUAD_PARAMETRIC
            };

            if (!double.TryParse(m.Groups[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double freqD))
                continue;
            short freq = (short)Math.Clamp(Math.Round(freqD), 10, 24000);

            float gain = 0f;
            if (m.Groups[4].Success && float.TryParse(m.Groups[4].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float gVal))
                gain = Math.Clamp(gVal, -24f, 24f);

            float q = 0.71f;
            if (m.Groups[5].Success && float.TryParse(m.Groups[5].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float qVal))
                q = Math.Clamp(qVal, 0.1f, 20f);

            parsed.Add((enabled, bType, freq, gain, q));
        }

        if (parsed.Count == 0)
        {
            MessageBox.Show("No valid Equalizer APO filter lines were found.", "Import EQ", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var filters = HPToyAppService.Instance.Device.GetActivePreset().Filters;
        const int maxBands = 7;
        int applyCount = Math.Min(parsed.Count, maxBands);

        for (int i = 0; i < maxBands; i++)
        {
            var b = filters.GetBiquad((byte)i); if (b == null) continue;
            if (i < applyCount)
            {
                var item = parsed[i];
                b.SetEnabled(item.Enabled);
                b.GetParams().SetTypeValue(item.Type);
                b.GetParams().SetFreq(item.Freq);
                b.GetParams().SetDbVolume(item.Gain);
                b.GetParams().SetQFac(item.Q);
            }
            else
            {
                b.SetEnabled(false);
                b.GetParams().SetTypeValue(BIQUAD_OFF);
            }
        }

        filters.SetPEQEnabled(true);
        await HPToyAppService.Instance.RunWithAutoMuteAsync(() => filters.SendBypassToggleToPeripheral());

        BiquadCombo.SelectedIndex = 0;
        Refresh();

        string msg = $"Imported {applyCount} filter(s).";
        if (parsed.Count > maxBands)
            msg += $"\n(Skipped {parsed.Count - maxBands} extra filter(s) beyond band {maxBands}.)";
        if (preampDb.HasValue)
            msg += $"\nRecommended Preamp: {(Math.Abs(preampDb.Value) < 0.05f ? 0f : preampDb.Value):+0.0;-0.0;0.0} dB (adjust Master Volume if clipping occurs).";

        MessageBox.Show(msg, "Import EQ Complete", MessageBoxButton.OK, MessageBoxImage.None);
    }

    private void GraphZoom_Click(object sender, RoutedEventArgs e)
    {
        _graphZoomed = !_graphZoomed;
        GraphZoomBtn.Content = _graphZoomed ? "Scale: Auto" : "Scale: ±15dB";
        UpdateFreqResponseGraph();
    }

    private void FreqResponseCanvas_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateFreqResponseGraph();

    private void UpdateFreqResponseGraph()
    {
        if (FreqResponseCanvas == null) return;
        double w = FreqResponseCanvas.ActualWidth;
        double h = FreqResponseCanvas.ActualHeight;
        if (w <= 10 || h <= 10) return;

        FreqResponseCanvas.Children.Clear();

        const double minFreq = 20.0;
        const double maxFreq = 20000.0;
        double logMin = Math.Log10(minFreq);
        double logMax = Math.Log10(maxFreq);

        var preset = HPToyAppService.Instance.Device?.GetActivePreset();
        var filters = preset?.Filters;
        if (filters == null) return;

        var activeBand = filters.GetActiveBiquad();
        int steps = Math.Max(120, (int)(w / 2));
        var bandDbs = new double[steps + 1];
        var totalDbs = new double[steps + 1];
        double peakAbs = 0.0;

        for (int i = 0; i <= steps; i++)
        {
            double ratio = (double)i / steps;
            double freq = Math.Pow(10.0, logMin + ratio * (logMax - logMin));

            if (activeBand != null && filters.IsPEQEnabled())
            {
                float bAfr = Math.Max(1e-5f, activeBand.GetAFR((float)freq));
                bandDbs[i] = 20.0 * Math.Log10(bAfr);
                peakAbs = Math.Max(peakAbs, Math.Abs(bandDbs[i]));
            }

            float tAfr = Math.Max(1e-5f, filters.GetAFR((float)freq));
            totalDbs[i] = 20.0 * Math.Log10(tAfr);
            peakAbs = Math.Max(peakAbs, Math.Abs(totalDbs[i]));
        }

        double maxDb = _graphZoomed
            ? (peakAbs <= 5.0 ? 6.0 : (peakAbs <= 11.0 ? 12.0 : 18.0))
            : 15.0;
        double minDb = -maxDb;
        double gridStep = maxDb <= 6.0 ? 4.0 : (maxDb <= 12.0 ? 8.0 : 10.0);

        double FreqToX(double f) => (Math.Log10(f) - logMin) / (logMax - logMin) * w;
        double DbToY(double db) => (maxDb - Math.Clamp(db, minDb, maxDb)) / (maxDb - minDb) * h;

        var gridBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(45, 140, 140, 140));
        var zeroBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(110, 160, 160, 160));
        var textBrush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(180, 150, 150, 150));

        // 水平グリッド (+gridStep, 0, -gridStep dB)
        foreach (double db in new[] { -gridStep, 0.0, gridStep })
        {
            double y = DbToY(db);
            FreqResponseCanvas.Children.Add(new System.Windows.Shapes.Line
            {
                X1 = 0, X2 = w, Y1 = y, Y2 = y,
                Stroke = db == 0.0 ? zeroBrush : gridBrush,
                StrokeThickness = db == 0.0 ? 1.2 : 0.8
            });
            var lbl = new TextBlock { Text = $"{db:+0;-0;0}dB", FontSize = 9, Foreground = textBrush };
            Canvas.SetLeft(lbl, 3);
            Canvas.SetTop(lbl, Math.Max(0, y - 12));
            FreqResponseCanvas.Children.Add(lbl);
        }

        // 垂直グリッド (対数周波数目盛り)
        var ticks = new (double Freq, string Label)[]
        {
            (50, "50"), (100, "100"), (200, "200"), (500, "500"),
            (1000, "1k"), (2000, "2k"), (5000, "5k"), (10000, "10k")
        };
        foreach (var t in ticks)
        {
            double x = FreqToX(t.Freq);
            FreqResponseCanvas.Children.Add(new System.Windows.Shapes.Line
            {
                X1 = x, X2 = x, Y1 = 0, Y2 = h,
                Stroke = gridBrush, StrokeThickness = 0.8
            });
            var lbl = new TextBlock { Text = t.Label, FontSize = 9, Foreground = textBrush };
            Canvas.SetLeft(lbl, x + 2);
            Canvas.SetTop(lbl, h - 14);
            FreqResponseCanvas.Children.Add(lbl);
        }

        var bandPoints = new System.Windows.Media.PointCollection();
        var totalPoints = new System.Windows.Media.PointCollection();

        for (int i = 0; i <= steps; i++)
        {
            double x = (double)i / steps * w;
            if (activeBand != null && activeBand.IsEnabled() && filters.IsPEQEnabled())
                bandPoints.Add(new Point(x, DbToY(bandDbs[i])));
            totalPoints.Add(new Point(x, DbToY(totalDbs[i])));
        }

        if (bandPoints.Count > 0)
        {
            FreqResponseCanvas.Children.Add(new System.Windows.Shapes.Polyline
            {
                Points = bandPoints,
                Stroke = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(220, 230, 115, 0)),
                StrokeThickness = 1.6,
                StrokeDashArray = new System.Windows.Media.DoubleCollection { 4, 2 }
            });
        }

        FreqResponseCanvas.Children.Add(new System.Windows.Shapes.Polyline
        {
            Points = totalPoints,
            Stroke = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0, 170, 255)),
            StrokeThickness = 2.2
        });
    }
}