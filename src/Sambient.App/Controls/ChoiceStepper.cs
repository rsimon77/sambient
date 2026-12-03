using System.Collections;
using System.Collections.Specialized;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Styling;
using Sambient.App.Tips;
using Sambient.App.ViewModels;

namespace Sambient.App.Controls;

/// <summary>
/// Compact list-parameter selector for long lists: ◀ [current entry ▾] ▶. The arrows step to the previous / next enabled entry,
/// a click on the entry opens the whole list (an ordinary <see cref="ComboBox"/> underneath, bound to the same items).
/// The stepper never gets narrower than its longest entry needs (it raises its own MinWidth), so a fixed Width in a layout or a large
/// UI scale cannot clip a name such as "L.S.RN" or "INFINITY M".
/// </summary>
public sealed class ChoiceStepper : Grid
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty = AvaloniaProperty.Register<ChoiceStepper, IEnumerable?>(nameof(ItemsSource));
    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<ChoiceStepper, object?>(nameof(SelectedItem), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty = AvaloniaProperty.Register<ChoiceStepper, IDataTemplate?>(nameof(ItemTemplate));
    /// <summary>Tooltip topic of the entry box (usually the HelpId of the selected entry).</summary>
    public static readonly StyledProperty<string?> TopicProperty = AvaloniaProperty.Register<ChoiceStepper, string?>(nameof(Topic));
    public static readonly StyledProperty<double> DropDownHeightProperty = AvaloniaProperty.Register<ChoiceStepper, double>(nameof(DropDownHeight), 380);

    private readonly ComboBox _combo;
    private readonly Button _prev, _next;

    public ChoiceStepper()
    {
        ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto");
        _prev = new Button { Content = "◀", Classes = { "small", "step" } };
        _next = new Button { Content = "▶", Classes = { "small", "step" } };
        _combo = new ComboBox { HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch, MinWidth = 0, Classes = { "stepcombo" } };
        _combo.Styles.Add(new Style(x => x.OfType<ComboBoxItem>())
        {
            Setters = { new Setter(IsEnabledProperty, new Binding("IsEnabled")) },
        });
        SetColumn(_combo, 1); SetColumn(_next, 2);
        Children.Add(_prev); Children.Add(_combo); Children.Add(_next);

        _combo.Bind(ItemsControl.ItemsSourceProperty, this.GetObservable(ItemsSourceProperty));
        _combo.Bind(ItemsControl.ItemTemplateProperty, this.GetObservable(ItemTemplateProperty));
        _combo.Bind(SelectingItemsControl.SelectedItemProperty, new Binding(nameof(SelectedItem)) { Source = this, Mode = BindingMode.TwoWay });
        _combo.Bind(ComboBox.MaxDropDownHeightProperty, this.GetObservable(DropDownHeightProperty));
        Help.SetTopic(_prev, "stepper.prev");
        Help.SetTopic(_next, "stepper.next");
        _prev.Click += (_, _) => Step(-1);
        _next.Click += (_, _) => Step(1);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TopicProperty) Help.SetTopic(_combo, change.GetNewValue<string?>());
        else if (change.Property == ItemsSourceProperty)
        {
            if (change.OldValue is INotifyCollectionChanged o) o.CollectionChanged -= OnItemsChanged;
            if (change.NewValue is INotifyCollectionChanged n) n.CollectionChanged += OnItemsChanged;
            FitLongest();
        }
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => FitLongest();

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        FitLongest();
    }

    // ComboBox chrome around the text (Fluent template): 32 px drop-down glyph column, 8 px padding each side, 1 px border each side,
    // the stepcombo margin (2 px each side), plus a little slack for rounding
    private const double ComboChrome = 32 + 16 + 2 + 4 + 4;

    /// <summary>Raises MinWidth so the widest entry fits next to the two arrow buttons (computed when the items change).</summary>
    private void FitLongest()
    {
        if (ItemsSource == null || VisualRoot == null) return;
        var face = new Typeface(_combo.FontFamily, _combo.FontStyle, _combo.FontWeight);
        double widest = 0;
        foreach (var item in ItemsSource)
        {
            string? text = DisplayText(item);
            if (string.IsNullOrEmpty(text)) continue;
            using var layout = new TextLayout(text, face, _combo.FontSize, null);
            widest = Math.Max(widest, layout.WidthIncludingTrailingWhitespace);
        }
        _prev.Measure(Size.Infinity); _next.Measure(Size.Infinity);
        double need = Math.Ceiling(widest + ComboChrome + _prev.DesiredSize.Width + _next.DesiredSize.Width);
        if (Math.Abs(MinWidth - need) > 0.5) MinWidth = need;
    }

    /// <summary>What the entry box shows for an item: its Text property (the option records) or ToString().</summary>
    private static string? DisplayText(object? item)
    {
        if (item == null) return null;
        var p = item.GetType().GetProperty("Text", BindingFlags.Public | BindingFlags.Instance);
        return p?.PropertyType == typeof(string) ? (string?)p.GetValue(item) : item.ToString();
    }

    public IEnumerable? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }
    public object? SelectedItem { get => GetValue(SelectedItemProperty); set => SetValue(SelectedItemProperty, value); }
    public IDataTemplate? ItemTemplate { get => GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }
    public string? Topic { get => GetValue(TopicProperty); set => SetValue(TopicProperty, value); }
    public double DropDownHeight { get => GetValue(DropDownHeightProperty); set => SetValue(DropDownHeightProperty, value); }

    private static bool Enabled(object? o) => o switch
    {
        ChoiceOption c => c.IsEnabled,
        WaveOption w => w.IsAvailable,
        _ => true,
    };

    private void Step(int dir)
    {
        if (ItemsSource == null) return;
        var items = ItemsSource.Cast<object?>().ToList();
        int i = items.IndexOf(SelectedItem);
        for (int j = i + dir; j >= 0 && j < items.Count; j += dir)
            if (Enabled(items[j])) { SelectedItem = items[j]; return; }
    }
}
