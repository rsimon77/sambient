using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Styling;
using Sambient.App.Tips;
using Sambient.App.ViewModels;

namespace Sambient.App.Controls;

/// <summary>
/// Compact list-parameter selector for long lists: ◀ [current entry ▾] ▶. The arrows step to the previous / next enabled entry,
/// a click on the entry opens the whole list (an ordinary <see cref="ComboBox"/> underneath, bound to the same items).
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
