using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Sambient.App.FxChain;
using Sambient.App.Tips;

namespace Sambient.App.Controls;

/// <summary>
/// The signal-flow strip above the FX row: [LINE IN] LAYERS → SENDS → REVERB → (PTN LVL | MASTER FX, order by FX ROUTING) → VOL → OUT,
/// each block showing a live peak bar from the engine's lock-free meters and its key setting. Custom drawn (vector, crisp at every UI scale,
/// one cheap invalidation at 30 Hz); all geometry comes from <see cref="FxChainLayout"/>. A click on a block raises <see cref="BlockClicked"/>.
/// </summary>
public sealed class FxChainView : Avalonia.Controls.Control
{
    public static readonly StyledProperty<FxChainState?> StateProperty = AvaloniaProperty.Register<FxChainView, FxChainState?>(nameof(State));
    public FxChainState? State { get => GetValue(StateProperty); set => SetValue(StateProperty, value); }

    /// <summary>A block was clicked (left button).</summary>
    public event Action<FxBlock>? BlockClicked;

    // ---- palette (Styles/Panel.axaml: matte anthracite, silk-screen greys, LED green / amber / red)
    private static readonly Typeface Face = new("Inter", FontStyle.Normal, FontWeight.Bold), Mono = new("Menlo, Consolas, monospace");
    private static IBrush B(string hex, double alpha = 1) => new SolidColorBrush(Color.Parse(hex), alpha);
    private static readonly IBrush BlockFill = B("#202328"), BlockHover = B("#2a2e34"), BarBg = B("#121417"), Silk = B("#9aa1ad"), SilkBright = B("#d5d9e0");
    private static readonly IBrush Green = B("#7be495"), Amber = B("#ffb454"), Red = B("#c23a30"), Blue = B("#5fb3ff");
    private static readonly Pen Outline = new(B("#3a3f47"), 1), OutlineHot = new(B("#6b7384"), 1);

    private IReadOnlyList<(FxBlock Block, Rect Rect)> _blocks = [];
    private (double W, double H, bool Pre, bool Line) _layoutKey;
    private FxBlock? _hover;
    private readonly Dictionary<(string, int, int, bool), FormattedText> _text = new();

    public FxChainView()
    {
        ClipToBounds = true;
        Height = 42;
    }

    /// <summary>The block rectangles for the current size and routing (control coordinates).</summary>
    public IReadOnlyList<(FxBlock Block, Rect Rect)> Blocks
    {
        get
        {
            var s = State ?? FxChainState.Empty;
            var key = (Bounds.Width, Bounds.Height, s.Pre, s.LineActive);
            if (key != _layoutKey || _blocks.Count == 0)
            {
                _layoutKey = key;
                _blocks = FxChainLayout.Compute(Bounds.Width, Bounds.Height, s.Pre, s.LineActive);
            }
            return _blocks;
        }
    }

    protected override Size MeasureOverride(Size availableSize)
        => new(double.IsInfinity(availableSize.Width) ? 900 : availableSize.Width, Height);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == StateProperty) InvalidateVisual();
    }

    // ------------------------------------------------------------------ input

    private static string TopicOf(FxBlock b) => b switch
    {
        FxBlock.Line => "chain.line", FxBlock.Layers => "chain.layers", FxBlock.Sends => "chain.sends", FxBlock.Grain => "chain.grain", FxBlock.Reverb => "chain.reverb",
        FxBlock.MasterFx => "chain.fx", FxBlock.PatternLevel => "chain.ptn", FxBlock.Volume => "chain.vol", _ => "chain.out",
    };

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var hit = FxChainLayout.HitTest(Blocks, e.GetPosition(this));
        if (hit == _hover) return;
        _hover = hit;
        Help.SetTopic(this, hit is { } b ? TopicOf(b) : "chain.view");     // the tooltip follows the block under the pointer
        Cursor = hit == null ? null : new Cursor(StandardCursorType.Hand);
        InvalidateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (_hover == null) return;
        _hover = null; Help.SetTopic(this, "chain.view"); Cursor = null;
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (FxChainLayout.HitTest(Blocks, e.GetPosition(this)) is { } b) { BlockClicked?.Invoke(b); e.Handled = true; }
    }

    // ------------------------------------------------------------------ drawing

    private FormattedText Txt(string s, double size, IBrush brush, int brushId, bool mono = false)
    {
        var key = (s, (int)(size * 10), brushId, mono);
        if (_text.TryGetValue(key, out var ft)) return ft;
        if (_text.Count > 300) _text.Clear();
        ft = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, mono ? Mono : Face, size, brush);
        _text[key] = ft;
        return ft;
    }

    /// <summary>Bar colour for a 0..1 fraction: green, amber from about -12 dBFS, red from about -3 dBFS.</summary>
    private static IBrush LevelBrush(double f) => f > 0.95 ? Red : f > 0.8 ? Amber : Green;

    private static void HBar(DrawingContext ctx, Rect r, float peak, double alpha = 1)
    {
        ctx.DrawRectangle(BarBg, null, r);
        double f = FxChainLayout.BarFraction(peak);
        if (f <= 0) return;
        using (ctx.PushOpacity(alpha)) ctx.DrawRectangle(LevelBrush(f), null, new Rect(r.X, r.Y, Math.Max(1, r.Width * f), r.Height));
    }

    public override void Render(DrawingContext ctx)
    {
        var s = State ?? FxChainState.Empty;
        var blocks = Blocks;
        // arrows first (under the blocks), then the blocks
        for (int i = 0; i + 1 < blocks.Count; i++)
        {
            var (b, r) = blocks[i];
            var next = blocks[i + 1].Rect;
            if (b == FxBlock.Line) continue;                                 // the LINE IN route is drawn as an arc below
            DrawArrow(ctx, r.Right, next.X, r.Center.Y, SourceLevel(s, b));
        }
        if (s.LineActive) DrawLineRoute(ctx, s, blocks);
        foreach (var (b, r) in blocks) DrawBlock(ctx, s, b, r);
    }

    private static float SourceLevel(FxChainState s, FxBlock b) => b switch
    {
        FxBlock.Layers => s.LayerLevels.Max(), FxBlock.Sends => Math.Max(Math.Max(s.SendReverb, s.SendShimmer), s.SendGrain), FxBlock.Grain => s.GrainLevel, FxBlock.Reverb => s.ReverbLevel,
        FxBlock.MasterFx => s.FxLevel, FxBlock.PatternLevel => s.PatternLevel, FxBlock.Volume => s.VolumeLevel, _ => 0f,
    };

    private static void DrawArrow(DrawingContext ctx, double x0, double x1, double y, float level)
    {
        bool live = FxChainLayout.BarFraction(level) > 0.05;
        var pen = new Pen(live ? Green : B("#4a505a"), 1.25);
        double yy = Math.Round(y) + 0.5;
        ctx.DrawLine(pen, new Point(x0 + 2, yy), new Point(x1 - 4, yy));
        var head = new StreamGeometry();
        using (var g = head.Open())
        {
            g.BeginFigure(new Point(x1 - 1, yy), true);
            g.LineTo(new Point(x1 - 6, yy - 3.5)); g.LineTo(new Point(x1 - 6, yy + 3.5));
            g.EndFigure(true);
        }
        ctx.DrawGeometry(live ? Green : B("#4a505a"), null, head);
    }

    /// <summary>LINE IN joins the chain at the mix point (after the reverb) when LINE IN -> FX is on, otherwise it bypasses FX and pattern level and enters just before VOL.</summary>
    private static void DrawLineRoute(DrawingContext ctx, FxChainState s, IReadOnlyList<(FxBlock Block, Rect Rect)> blocks)
    {
        var line = blocks.First(b => b.Block == FxBlock.Line).Rect;
        var target = blocks.First(b => b.Block == (s.LineFx ? FxBlock.Reverb : FxBlock.Volume)).Rect;
        bool live = FxChainLayout.BarFraction(s.LineLevel) > 0.05;
        var color = live ? Blue : B("#4a505a");
        var pen = new Pen(color, 1.25, s.LineFx ? null : new DashStyle([3, 2], 0));
        double x0 = line.Center.X, x1 = target.Center.X, y0 = line.Y, y1 = target.Y, top = 2.5;
        var geo = new StreamGeometry();
        using (var g = geo.Open())
        {
            g.BeginFigure(new Point(x0, y0), false);
            g.CubicBezierTo(new Point(x0, top - 2), new Point(x1, top - 2), new Point(x1, y1 - 3));
            g.EndFigure(false);
        }
        ctx.DrawGeometry(null, pen, geo);
        var head = new StreamGeometry();
        using (var g = head.Open())
        {
            g.BeginFigure(new Point(x1, y1 - 0.5), true);
            g.LineTo(new Point(x1 - 3.5, y1 - 6)); g.LineTo(new Point(x1 + 3.5, y1 - 6));
            g.EndFigure(true);
        }
        ctx.DrawGeometry(color, null, head);
    }

    private void DrawBlock(DrawingContext ctx, FxChainState s, FxBlock b, Rect r)
    {
        bool dim = b switch { FxBlock.MasterFx => s.FxOff, FxBlock.Reverb => s.ReverbOff, FxBlock.Grain => s.GrainOff, _ => false };
        var rr = new Rect(r.X + 0.5, r.Y + 0.5, r.Width - 1, r.Height - 1);
        using (ctx.PushOpacity(dim ? 0.5 : 1))
        {
            ctx.DrawRectangle(_hover == b ? BlockHover : BlockFill, _hover == b ? OutlineHot : Outline, rr, 3, 3);
            double x = r.X + 6, w = r.Width - 12;
            (string title, string text) = b switch
            {
                FxBlock.Line => ("LINE IN", s.LineFx ? "→ FX" : "BYPASS FX"),
                FxBlock.Layers => ("LAYERS", "L" + (s.SelectedLayer + 1)),
                FxBlock.Sends => ("SENDS", ""),
                FxBlock.Grain => ("GRAIN", s.GrainText),
                FxBlock.Reverb => ("REVERB", s.ReverbText),
                FxBlock.MasterFx => ("MASTER FX", s.FxText),
                FxBlock.PatternLevel => ("PTN LVL", s.PatternText),
                FxBlock.Volume => ("VOL", s.VolumeText),
                _ => ("OUT", "L / R"),
            };
            ctx.DrawText(Txt(title, 8.5, Silk, 1), new Point(x, r.Y + 2));
            if (text.Length > 0) ctx.DrawText(Txt(text, 10, SilkBright, 2, mono: true), new Point(x, r.Y + 12));
            double barY = r.Bottom - 7, barH = 3;
            switch (b)
            {
                case FxBlock.Layers:
                    DrawLayerBars(ctx, s, r);
                    break;
                case FxBlock.Sends:
                    ctx.DrawText(Txt("R", 8, Silk, 3), new Point(x, r.Y + 10.5));
                    ctx.DrawText(Txt("S", 8, Silk, 3), new Point(x, r.Y + 18.5));
                    ctx.DrawText(Txt("G", 8, Silk, 3), new Point(x, r.Y + 26.5));
                    HBar(ctx, new Rect(x + 9, r.Y + 13, w - 9, 3), s.SendReverb);
                    HBar(ctx, new Rect(x + 9, r.Y + 21, w - 9, 3), s.SendShimmer);
                    HBar(ctx, new Rect(x + 9, r.Y + 29, w - 9, 3), s.SendGrain);
                    break;
                case FxBlock.Grain: HBar(ctx, new Rect(x, barY, w, barH), s.GrainLevel); break;
                case FxBlock.Reverb: HBar(ctx, new Rect(x, barY, w, barH), s.ReverbLevel); break;
                case FxBlock.MasterFx: HBar(ctx, new Rect(x, barY, w, barH), s.FxLevel); break;
                case FxBlock.PatternLevel: HBar(ctx, new Rect(x, barY, w, barH), s.PatternLevel); break;
                case FxBlock.Volume: HBar(ctx, new Rect(x, barY, w, barH), s.VolumeLevel); break;
                case FxBlock.Line: HBar(ctx, new Rect(x, barY, w, barH), s.LineLevel); break;
                case FxBlock.Out:
                    HBar(ctx, new Rect(x, r.Bottom - 10, w, 3), s.OutLeft);
                    HBar(ctx, new Rect(x, r.Bottom - 6, w, 3), s.OutRight);
                    break;
            }
        }
    }

    private void DrawLayerBars(DrawingContext ctx, FxChainState s, Rect r)
    {
        // four vertical bars on the right half of the block, the selected layer outlined
        double bw = 7, gap = 4, total = 4 * bw + 3 * gap, x0 = r.Right - 8 - total, top = r.Y + 4, h = r.Height - 8;
        for (int i = 0; i < 4; i++)
        {
            var bar = new Rect(x0 + i * (bw + gap), top, bw, h);
            ctx.DrawRectangle(BarBg, i == s.SelectedLayer ? new Pen(Red, 1) : null, bar);
            double f = FxChainLayout.BarFraction(i < s.LayerLevels.Length ? s.LayerLevels[i] : 0);
            if (f > 0)
            {
                bool muted = i < s.LayerMuted.Length && s.LayerMuted[i];
                using (ctx.PushOpacity(muted ? 0.35 : 1)) ctx.DrawRectangle(LevelBrush(f), null, new Rect(bar.X, bar.Bottom - h * f, bw, Math.Max(1, h * f)));
            }
        }
    }
}
