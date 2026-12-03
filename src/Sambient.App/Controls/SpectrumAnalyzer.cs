using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Sambient.App.Controls;

/// <summary>
/// Real-time spectrum analyzer, custom drawn: log frequency axis 20 Hz - 20 kHz, -90..0 dBFS, a gradient-filled area with a bright line
/// in the accent colour, a decaying peak-hold line and a faint grid labelled 100 Hz / 1 k / 10 k. The numbers come from a
/// <see cref="SpectrumModel"/> (updated by the view model at the 30 Hz tick, which bumps <see cref="Frame"/> to repaint).
/// Pens, brushes and labels are created once; a frame allocates only its two small stream geometries (the model itself allocates nothing).
/// </summary>
public sealed class SpectrumAnalyzer : Avalonia.Controls.Control
{
    public static readonly StyledProperty<SpectrumModel?> ModelProperty = AvaloniaProperty.Register<SpectrumAnalyzer, SpectrumModel?>(nameof(Model));
    /// <summary>Bound to a counter that the view model increments after every model update.</summary>
    public static readonly StyledProperty<int> FrameProperty = AvaloniaProperty.Register<SpectrumAnalyzer, int>(nameof(Frame));
    public static readonly StyledProperty<bool> IsActiveProperty = AvaloniaProperty.Register<SpectrumAnalyzer, bool>(nameof(IsActive), true);

    static readonly Color Accent = Color.Parse("#5fb3ff");
    private static readonly IBrush Back = new SolidColorBrush(Color.Parse("#14161b"));
    private static readonly Pen Border = new(new SolidColorBrush(Color.Parse("#2f343d")), 1);
    private static readonly Pen GridMinor = new(new SolidColorBrush(Color.FromArgb(0x26, 0x9a, 0xa1, 0xad)), 1);
    private static readonly Pen GridMajor = new(new SolidColorBrush(Color.FromArgb(0x4a, 0x9a, 0xa1, 0xad)), 1);
    private static readonly Pen LinePen = new(new SolidColorBrush(Color.FromRgb(0xa8, 0xd8, 0xff)), 1.4, lineJoin: PenLineJoin.Round);
    private static readonly Pen PeakPen = new(new SolidColorBrush(Color.FromArgb(0xb0, 0xff, 0xe2, 0x7a)), 1);
    private static readonly IBrush Fill = new LinearGradientBrush
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(Color.FromArgb(0xb4, Accent.R, Accent.G, Accent.B), 0),
            new GradientStop(Color.FromArgb(0x3c, Accent.R, Accent.G, Accent.B), 0.55),
            new GradientStop(Color.FromArgb(0x06, Accent.R, Accent.G, Accent.B), 1),
        },
    };
    private static readonly IBrush LabelBrush = new SolidColorBrush(Color.FromArgb(0xb8, 0x9a, 0xa1, 0xad));
    private static readonly double[] MinorHz = [30, 40, 50, 60, 70, 80, 90, 200, 300, 400, 500, 600, 700, 800, 900, 2000, 3000, 4000, 5000, 6000, 7000, 8000, 9000];
    private static readonly double[] MajorHz = [100, 1000, 10000];
    private static readonly string[] MajorText = ["100", "1k", "10k"];
    private static readonly double[] DbLines = [-15, -30, -45, -60, -75];

    private FormattedText[]? _freqLabels, _dbLabels;

    static SpectrumAnalyzer() => AffectsRender<SpectrumAnalyzer>(ModelProperty, FrameProperty, IsActiveProperty);

    public SpectrumModel? Model { get => GetValue(ModelProperty); set => SetValue(ModelProperty, value); }
    public int Frame { get => GetValue(FrameProperty); set => SetValue(FrameProperty, value); }
    public bool IsActive { get => GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }

    private static FormattedText Label(string s) => new(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Inter"), 9, LabelBrush);

    public override void Render(DrawingContext ctx)
    {
        var bounds = new Rect(Bounds.Size);
        if (bounds.Width < 20 || bounds.Height < 20) return;
        ctx.DrawRectangle(Back, Border, new Rect(0.5, 0.5, bounds.Width - 1, bounds.Height - 1), 4, 4);

        // plot area (room for the frequency labels at the bottom, dB labels sit inside at the left)
        const double padL = 3, padR = 3, padT = 4, padB = 13;
        double w = bounds.Width - padL - padR, h = bounds.Height - padT - padB;
        if (w < 10 || h < 10) return;
        double X(double hz) => padL + Math.Round(SpectrumModel.FreqToX(hz) * w - 0.5) + 0.5;
        double Y(double db) => padT + SpectrumModel.DbToY(db) * h;

        foreach (double hz in MinorHz) { double x = X(hz); ctx.DrawLine(GridMinor, new Point(x, padT), new Point(x, padT + h)); }
        foreach (double db in DbLines) { double y = Math.Round(Y(db)) + 0.5; ctx.DrawLine(GridMinor, new Point(padL, y), new Point(padL + w, y)); }
        _freqLabels ??= MajorText.Select(Label).ToArray();
        _dbLabels ??= DbLines.Select(d => Label(((int)d).ToString(CultureInfo.InvariantCulture))).ToArray();
        for (int i = 0; i < MajorHz.Length; i++)
        {
            double x = X(MajorHz[i]);
            ctx.DrawLine(GridMajor, new Point(x, padT), new Point(x, padT + h));
            ctx.DrawText(_freqLabels[i], new Point(x - _freqLabels[i].Width / 2, padT + h + 1));
        }
        for (int i = 0; i < DbLines.Length; i += 2) ctx.DrawText(_dbLabels[i], new Point(padL + 2, Y(DbLines[i]) - 11));

        var m = Model;
        if (m == null || !IsActive) return;
        int n = SpectrumModel.Points;
        double step = w / (n - 1);
        // (a StreamGeometry is not cleared by Open(): a fresh one per frame, two small objects at 30 Hz)
        var fillGeo = new StreamGeometry();
        using (var g = fillGeo.Open())
        {
            g.BeginFigure(new Point(padL, padT + h), true);
            for (int p = 0; p < n; p++) g.LineTo(new Point(padL + p * step, Y(m.Level[p])));
            g.LineTo(new Point(padL + w, padT + h));
            g.EndFigure(true);
        }
        ctx.DrawGeometry(Fill, null, fillGeo);
        var lineGeo = new StreamGeometry();
        using (var g = lineGeo.Open())
        {
            g.BeginFigure(new Point(padL, Y(m.Level[0])), false);
            for (int p = 1; p < n; p++) g.LineTo(new Point(padL + p * step, Y(m.Level[p])));
            g.EndFigure(false);
        }
        ctx.DrawGeometry(null, LinePen, lineGeo);
        for (int p = 1; p < n; p++)
        {
            if (m.Peak[p] <= SpectrumModel.FloorDb + 0.5f) continue;
            ctx.DrawLine(PeakPen, new Point(padL + (p - 1) * step, Y(m.Peak[p - 1])), new Point(padL + p * step, Y(m.Peak[p])));
        }
    }
}
