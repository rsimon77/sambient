using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Sambient.App.Tips;

/// <summary>
/// The rich tooltip content: bold title, wrapped body, dim range / shortcut lines and the MIDI-learn hint. Rebuilt whenever
/// <see cref="TopicId"/> changes (context-dependent tooltips just re-point the id).
/// </summary>
public sealed class HelpTip : Border
{
    public const double TipMaxWidth = 360;

    public static readonly StyledProperty<string?> TopicIdProperty = AvaloniaProperty.Register<HelpTip, string?>(nameof(TopicId));

    private static readonly IBrush TitleBrush = new SolidColorBrush(Color.Parse("#f2f4f8"));
    private static readonly IBrush BodyBrush = new SolidColorBrush(Color.Parse("#d3d7e0"));
    private static readonly IBrush DimBrush = new SolidColorBrush(Color.Parse("#8b91a0"));
    private static readonly IBrush LearnBrush = new SolidColorBrush(Color.Parse("#ffb454"));

    static HelpTip() => TopicIdProperty.Changed.AddClassHandler<HelpTip>((t, _) => t.Rebuild());

    public HelpTip()
    {
        MaxWidth = TipMaxWidth;
        Rebuild();
    }

    public string? TopicId { get => GetValue(TopicIdProperty); set => SetValue(TopicIdProperty, value); }

    /// <summary>The topic currently shown (null for an unknown id).</summary>
    public HelpTopic? Topic => HelpTexts.Get(TopicId);

    private static TextBlock Line(string text, IBrush brush, double size, FontWeight weight = FontWeight.Normal, double top = 0) => new()
    {
        Text = text, Foreground = brush, FontSize = size, FontWeight = weight, TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, top, 0, 0),
    };

    private void Rebuild()
    {
        var topic = Topic;
        var panel = new StackPanel { Orientation = Orientation.Vertical };
        if (topic != null)
        {
            panel.Children.Add(Line(topic.Title, TitleBrush, 13, FontWeight.Bold));
            panel.Children.Add(Line(topic.Body, BodyBrush, 12, top: 3));
            if (!string.IsNullOrEmpty(topic.Range)) panel.Children.Add(Line(HelpTexts.RangeLabel + ": " + topic.Range, DimBrush, 11, top: 5));
            if (!string.IsNullOrEmpty(topic.Shortcut)) panel.Children.Add(Line(HelpTexts.ShortcutLabel + ": " + topic.Shortcut, DimBrush, 11, top: 2));
            if (topic.MidiLearn) panel.Children.Add(Line(HelpTexts.MidiLearnHint, LearnBrush, 11, top: 5));
        }
        else if (TopicId != null) panel.Children.Add(Line(TopicId, DimBrush, 11));
        Child = panel;
    }
}
