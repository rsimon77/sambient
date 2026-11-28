using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Ctl = Avalonia.Controls.Control;

namespace Sambient.App.Tips;

/// <summary>
/// Attached property <c>help:Help.Topic="knob.harmonic"</c>: shows the rich <see cref="HelpTip"/> for the topic as the control's
/// tooltip (500 ms delay, also on disabled controls). The value may be bound to a view-model property for context-dependent tips.
/// <c>help:Help.HeaderTopic</c> does the same for the header toggle of an <see cref="Expander"/>.
/// </summary>
public static class Help
{
    public const int ShowDelayMs = 500;

    public static readonly AttachedProperty<string?> TopicProperty =
        AvaloniaProperty.RegisterAttached<Ctl, string?>("Topic", typeof(Help));

    public static readonly AttachedProperty<string?> HeaderTopicProperty =
        AvaloniaProperty.RegisterAttached<Expander, string?>("HeaderTopic", typeof(Help));

    static Help()
    {
        TopicProperty.Changed.AddClassHandler<Ctl>(OnTopicChanged);
        HeaderTopicProperty.Changed.AddClassHandler<Expander>(OnHeaderTopicChanged);
    }

    public static string? GetTopic(Ctl c) => c.GetValue(TopicProperty);
    public static void SetTopic(Ctl c, string? value) => c.SetValue(TopicProperty, value);
    public static string? GetHeaderTopic(Expander c) => c.GetValue(HeaderTopicProperty);
    public static void SetHeaderTopic(Expander c, string? value) => c.SetValue(HeaderTopicProperty, value);

    private static void OnTopicChanged(Ctl c, AvaloniaPropertyChangedEventArgs e)
    {
        var id = e.NewValue as string;
        if (string.IsNullOrEmpty(id))
        {
            if (ToolTip.GetTip(c) is HelpTip) ToolTip.SetTip(c, null);
            return;
        }
        if (ToolTip.GetTip(c) is HelpTip tip) tip.TopicId = id;
        else
        {
            ToolTip.SetTip(c, new HelpTip { TopicId = id });
            ToolTip.SetShowDelay(c, ShowDelayMs);
            ToolTip.SetShowOnDisabled(c, true);
        }
    }

    private static void OnHeaderTopicChanged(Expander ex, AvaloniaPropertyChangedEventArgs e)
    {
        ex.TemplateApplied -= OnExpanderTemplate;
        ex.TemplateApplied += OnExpanderTemplate;
        ApplyHeader(ex);
    }

    private static void OnExpanderTemplate(object? sender, TemplateAppliedEventArgs e)
    {
        if (sender is Expander ex) ApplyHeader(ex);
    }

    private static void ApplyHeader(Expander ex)
    {
        var id = GetHeaderTopic(ex);
        if (id == null) return;
        foreach (var d in ex.GetVisualDescendants())
            if (d is ToggleButton tb) { SetTopic(tb, id); return; }
    }

    /// <summary>The topic id shown by the control's tooltip (null when it has none).</summary>
    public static string? TopicOf(Ctl c) => ToolTip.GetTip(c) is HelpTip t ? t.TopicId : GetTopic(c);
}
