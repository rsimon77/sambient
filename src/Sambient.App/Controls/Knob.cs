using System.Globalization;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;

namespace Sambient.App.Controls;

/// <summary>
/// Custom-drawn rotary knob. Vertical drag changes the value (Shift = fine), mouse wheel steps it, double-click resets to
/// <see cref="DefaultValue"/>. Right-click opens a menu with MIDI Learn / Clear MIDI mapping (executes
/// <see cref="LearnCommand"/> / <see cref="ClearMappingCommand"/> with <see cref="MidiTarget"/> as parameter).
/// <see cref="DisplayText"/> (e.g. "775 ms") is shown under the knob; when null the raw value is shown.
/// </summary>
public class Knob : Avalonia.Controls.Control
{
    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<Knob, double>(nameof(Value), 0, defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<double> MinimumProperty = AvaloniaProperty.Register<Knob, double>(nameof(Minimum), 0);
    public static readonly StyledProperty<double> MaximumProperty = AvaloniaProperty.Register<Knob, double>(nameof(Maximum), 127);
    public static readonly StyledProperty<double> DefaultValueProperty = AvaloniaProperty.Register<Knob, double>(nameof(DefaultValue), 0);
    public static readonly StyledProperty<string?> LabelProperty = AvaloniaProperty.Register<Knob, string?>(nameof(Label));
    public static readonly StyledProperty<string?> DisplayTextProperty = AvaloniaProperty.Register<Knob, string?>(nameof(DisplayText));
    public static readonly StyledProperty<bool> IsBipolarProperty = AvaloniaProperty.Register<Knob, bool>(nameof(IsBipolar));
    public static readonly StyledProperty<bool> IsLearningProperty = AvaloniaProperty.Register<Knob, bool>(nameof(IsLearning));
    /// <summary>LATCH mode: 0 = normal, +1 / -1 = the MIDI knob waits for pickup and has to be turned up / down (a dashed ring segment shows the way).</summary>
    public static readonly StyledProperty<int> PickupDirectionProperty = AvaloniaProperty.Register<Knob, int>(nameof(PickupDirection));
    /// <summary>Physical position (0..1) of the waiting MIDI knob.</summary>
    public static readonly StyledProperty<double> PickupPositionProperty = AvaloniaProperty.Register<Knob, double>(nameof(PickupPosition));
    public static readonly StyledProperty<string?> MidiTargetProperty = AvaloniaProperty.Register<Knob, string?>(nameof(MidiTarget));
    public static readonly StyledProperty<double> ScaleProperty = AvaloniaProperty.Register<Knob, double>(nameof(Scale), 1.0);
    public static readonly StyledProperty<ICommand?> LearnCommandProperty = AvaloniaProperty.Register<Knob, ICommand?>(nameof(LearnCommand));
    public static readonly StyledProperty<ICommand?> ClearMappingCommandProperty = AvaloniaProperty.Register<Knob, ICommand?>(nameof(ClearMappingCommand));

    // hardware look: knurled anthracite cap, value ring in a warm LED colour, silk-screen label above, value below
    private static readonly IBrush BodyBrush = new RadialGradientBrush
    {
        Center = new RelativePoint(0.38, 0.30, RelativeUnit.Relative),
        GradientOrigin = new RelativePoint(0.38, 0.30, RelativeUnit.Relative),
        RadiusX = new RelativeScalar(0.85, RelativeUnit.Relative),
        RadiusY = new RelativeScalar(0.85, RelativeUnit.Relative),
        GradientStops = { new GradientStop(Color.Parse("#555b65"), 0), new GradientStop(Color.Parse("#2c3036"), 0.7), new GradientStop(Color.Parse("#1d2025"), 1) },
    };
    private static readonly IBrush CapBrush = new RadialGradientBrush
    {
        Center = new RelativePoint(0.4, 0.3, RelativeUnit.Relative),
        GradientOrigin = new RelativePoint(0.4, 0.3, RelativeUnit.Relative),
        RadiusX = new RelativeScalar(0.9, RelativeUnit.Relative),
        RadiusY = new RelativeScalar(0.9, RelativeUnit.Relative),
        GradientStops = { new GradientStop(Color.Parse("#464b54"), 0), new GradientStop(Color.Parse("#2a2d33"), 1) },
    };
    private static readonly IBrush TrackBrush = new SolidColorBrush(Color.Parse("#2f333a"));
    private static readonly IBrush AccentBrush = new SolidColorBrush(Color.Parse("#ff7a4d"));
    private static readonly IBrush LearnBrush = new SolidColorBrush(Color.Parse("#ffd166"));
    private static readonly IBrush TextBrush = new SolidColorBrush(Color.Parse("#e6e8ee"));
    private static readonly IBrush DimBrush = new SolidColorBrush(Color.Parse("#9aa1ad"));
    private static readonly IPen KnurlPen = new Pen(new SolidColorBrush(Color.Parse("#14161a")), 1.1);
    private static readonly IPen EdgePen = new Pen(new SolidColorBrush(Color.Parse("#0d0e10")), 1.5);
    private static readonly IPen RimPen = new Pen(new SolidColorBrush(Color.Parse("#6a7079")), 0.8);
    private static readonly StreamGeometry KnurlGeometry = BuildKnurl();

    private const double StartAngle = 135, SweepAngle = 270;
    private const double BaseWidth = 62, BaseHeight = 80;
    private bool _dragging;
    private double _lastY;

    static Knob()
    {
        AffectsMeasure<Knob>(ScaleProperty);
        AffectsRender<Knob>(ScaleProperty, ValueProperty, MinimumProperty, MaximumProperty, LabelProperty, DisplayTextProperty,
            IsBipolarProperty, IsLearningProperty, PickupDirectionProperty, PickupPositionProperty);
        FocusableProperty.OverrideDefaultValue<Knob>(true);
    }

    public Knob()
    {
        var learn = new MenuItem { Header = "MIDI Learn" };
        learn.Click += (_, _) => Execute(LearnCommand);
        var clear = new MenuItem { Header = "Clear MIDI mapping" };
        clear.Click += (_, _) => Execute(ClearMappingCommand);
        ContextMenu = new ContextMenu { ItemsSource = new[] { learn, clear } };
        Cursor = new Cursor(StandardCursorType.SizeNorthSouth);
    }

    public double Value { get => GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Minimum { get => GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
    public double Maximum { get => GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public double DefaultValue { get => GetValue(DefaultValueProperty); set => SetValue(DefaultValueProperty, value); }
    public string? Label { get => GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string? DisplayText { get => GetValue(DisplayTextProperty); set => SetValue(DisplayTextProperty, value); }
    public bool IsBipolar { get => GetValue(IsBipolarProperty); set => SetValue(IsBipolarProperty, value); }
    public bool IsLearning { get => GetValue(IsLearningProperty); set => SetValue(IsLearningProperty, value); }
    public int PickupDirection { get => GetValue(PickupDirectionProperty); set => SetValue(PickupDirectionProperty, value); }
    public double PickupPosition { get => GetValue(PickupPositionProperty); set => SetValue(PickupPositionProperty, value); }
    public string? MidiTarget { get => GetValue(MidiTargetProperty); set => SetValue(MidiTargetProperty, value); }
    /// <summary>Size factor (1 = 62x80 px; mixer strips and the dense voice rows use a smaller variant).</summary>
    public double Scale { get => GetValue(ScaleProperty); set => SetValue(ScaleProperty, value); }
    public ICommand? LearnCommand { get => GetValue(LearnCommandProperty); set => SetValue(LearnCommandProperty, value); }
    public ICommand? ClearMappingCommand { get => GetValue(ClearMappingCommandProperty); set => SetValue(ClearMappingCommandProperty, value); }

    private void Execute(ICommand? c)
    {
        if (c != null && c.CanExecute(MidiTarget)) c.Execute(MidiTarget);
    }

    private double Range => Math.Max(1e-9, Maximum - Minimum);
    private void SetClamped(double v) => Value = Math.Clamp(v, Minimum, Maximum);

    protected override Size MeasureOverride(Size availableSize) => new(BaseWidth * Scale, BaseHeight * Scale);

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var p = e.GetCurrentPoint(this);
        if (!p.Properties.IsLeftButtonPressed) return;
        if (e.ClickCount == 2) { SetClamped(DefaultValue); e.Handled = true; return; }
        _dragging = true;
        _lastY = p.Position.Y;
        e.Pointer.Capture(this);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_dragging) return;
        double y = e.GetPosition(this).Y;
        double dy = _lastY - y;
        _lastY = y;
        double perPixel = Range / 200.0;                 // 200 px of travel = full range
        if (e.KeyModifiers.HasFlag(KeyModifiers.Shift)) perPixel *= 0.1;
        SetClamped(Value + dy * perPixel);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_dragging) { _dragging = false; e.Pointer.Capture(null); e.Handled = true; }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _dragging = false;
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        double step = Range / 100.0;
        if (e.KeyModifiers.HasFlag(KeyModifiers.Shift)) step *= 0.1;
        SetClamped(Value + Math.Sign(e.Delta.Y) * step);
        e.Handled = true;
    }

    public override void Render(DrawingContext ctx)
    {
        double scale = Scale;
        using (ctx.PushTransform(Matrix.CreateScale(scale, scale)))
            RenderUnscaled(ctx, Bounds.Width / scale);
    }

    private void RenderUnscaled(DrawingContext ctx, double w)
    {
        var c = new Point(w / 2, 38);
        const double r = 23;
        double t = Math.Clamp((Value - Minimum) / Range, 0, 1);

        // value ring (track + active arc)
        DrawArc(ctx, c, r, 0, 1, new Pen(TrackBrush, 3.2, lineCap: PenLineCap.Round));
        var active = IsLearning ? LearnBrush : AccentBrush;
        var pen = new Pen(active, 3.2, lineCap: PenLineCap.Round);
        if (IsBipolar) DrawArc(ctx, c, r, Math.Min(0.5, t), Math.Max(0.5, t), pen);
        else DrawArc(ctx, c, r, 0, t, pen);

        if (PickupDirection != 0) DrawPickupHint(ctx, c, r, t);

        // knurled cap: gradient body, rim, notches around the edge, flat top with the pointer
        ctx.DrawEllipse(BodyBrush, EdgePen, c, 17, 17);
        using (ctx.PushTransform(Matrix.CreateTranslation(c.X, c.Y)))
            ctx.DrawGeometry(null, KnurlPen, KnurlGeometry);
        ctx.DrawEllipse(CapBrush, RimPen, c, 12.5, 12.5);
        double a = (StartAngle + SweepAngle * t) * Math.PI / 180.0;
        var p1 = new Point(c.X + Math.Cos(a) * 3, c.Y + Math.Sin(a) * 3);
        var p2 = new Point(c.X + Math.Cos(a) * 15.5, c.Y + Math.Sin(a) * 15.5);
        ctx.DrawLine(new Pen(IsLearning ? LearnBrush : TextBrush, 2.4, lineCap: PenLineCap.Round), p1, p2);

        if (!string.IsNullOrEmpty(Label)) DrawText(ctx, Label!, 9, DimBrush, w, 0, FontWeight.SemiBold);
        string value = IsLearning ? "learn…" : DisplayText ?? Value.ToString("0.#", CultureInfo.InvariantCulture);
        DrawText(ctx, value, 11, IsLearning ? LearnBrush : TextBrush, w, 65, FontWeight.Normal);
    }

    /// <summary>The 30 short radial notches of the knob edge (centred on the origin).</summary>
    private static StreamGeometry BuildKnurl()
    {
        var geo = new StreamGeometry();
        using var g = geo.Open();
        const int n = 30;
        for (int i = 0; i < n; i++)
        {
            double a = i * Math.PI * 2 / n;
            g.BeginFigure(new Point(Math.Cos(a) * 14.2, Math.Sin(a) * 14.2), false);
            g.LineTo(new Point(Math.Cos(a) * 16.6, Math.Sin(a) * 16.6));
            g.EndFigure(false);
        }
        return geo;
    }

    /// <summary>LATCH hint: a dashed ring segment from the MIDI knob's position to the stored value, a tick at the knob and an arrowhead pointing the way.</summary>
    private void DrawPickupHint(DrawingContext ctx, Point c, double r, double t)
    {
        double pos = Math.Clamp(PickupPosition, 0, 1);
        var dash = new Pen(LearnBrush, 2, new DashStyle(new double[] { 0.6, 2.4 }, 0), PenLineCap.Round);
        DrawArc(ctx, c, r + 5, Math.Min(pos, t), Math.Max(pos, t), dash);
        double a = (StartAngle + SweepAngle * pos) * Math.PI / 180.0;
        var tick = new Pen(LearnBrush, 2, lineCap: PenLineCap.Round);
        ctx.DrawLine(tick, new Point(c.X + Math.Cos(a) * (r - 3), c.Y + Math.Sin(a) * (r - 3)), new Point(c.X + Math.Cos(a) * (r + 9), c.Y + Math.Sin(a) * (r + 9)));
        // arrowhead at the tick: tangent direction clockwise (+1, value above the knob) or counter-clockwise (-1)
        double dir = PickupDirection > 0 ? 1 : -1;
        double tx = -Math.Sin(a) * dir, ty = Math.Cos(a) * dir;           // unit tangent (screen coordinates)
        var tip = new Point(c.X + Math.Cos(a) * (r + 5) + tx * 7, c.Y + Math.Sin(a) * (r + 5) + ty * 7);
        var b1 = new Point(c.X + Math.Cos(a) * (r + 9), c.Y + Math.Sin(a) * (r + 9));
        var b2 = new Point(c.X + Math.Cos(a) * (r + 1), c.Y + Math.Sin(a) * (r + 1));
        var geo = new StreamGeometry();
        using (var g = geo.Open()) { g.BeginFigure(tip, true); g.LineTo(b1); g.LineTo(b2); g.EndFigure(true); }
        ctx.DrawGeometry(LearnBrush, null, geo);
    }

    private static void DrawArc(DrawingContext ctx, Point c, double r, double t0, double t1, Pen pen)
    {
        if (t1 - t0 < 0.002) return;
        double a0 = (StartAngle + SweepAngle * t0) * Math.PI / 180.0;
        double a1 = (StartAngle + SweepAngle * t1) * Math.PI / 180.0;
        var geo = new StreamGeometry();
        using (var g = geo.Open())
        {
            g.BeginFigure(new Point(c.X + Math.Cos(a0) * r, c.Y + Math.Sin(a0) * r), false);
            g.ArcTo(new Point(c.X + Math.Cos(a1) * r, c.Y + Math.Sin(a1) * r), new Size(r, r), 0,
                (t1 - t0) * SweepAngle > 180, SweepDirection.Clockwise);
            g.EndFigure(false);
        }
        ctx.DrawGeometry(null, pen, geo);
    }

    /// <summary>Draws centred text; text wider than the knob is shrunk to fit.</summary>
    private static void DrawText(DrawingContext ctx, string text, double size, IBrush brush, double width, double y, FontWeight weight)
    {
        var face = new Typeface("Inter", FontStyle.Normal, weight);
        var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, size, brush);
        if (ft.Width > width - 2 && ft.Width > 0)
            ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, face, Math.Max(6.5, size * (width - 2) / ft.Width), brush);
        ctx.DrawText(ft, new Point((width - ft.Width) / 2, y));
    }
}
