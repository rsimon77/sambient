using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Sambient.App.Controls;
using Xunit;

namespace Sambient.App.Tests;

[Collection("headless-ui")]
public class ChoiceStepperFitTests
{
    private sealed record Opt(string Text);

    [AvaloniaFact]
    public void AFixedWidthStepper_GrowsToFitItsLongestEntry_AndFollowsTheItems()
    {
        var items = new System.Collections.ObjectModel.ObservableCollection<Opt> { new("OFF"), new("INFINITY M"), new("L.S.RN") };
        var st = new ChoiceStepper { Width = 90, ItemsSource = items, SelectedItem = items[1] };
        var w = new Window { Content = new StackPanel { Children = { st } }, Width = 600, Height = 200 };
        w.Show();
        w.UpdateLayout();
        var combo = st.Children.OfType<ComboBox>().Single();
        double text = new TextLayout("INFINITY M", new Typeface(combo.FontFamily, combo.FontStyle, combo.FontWeight), combo.FontSize, null).WidthIncludingTrailingWhitespace;
        Assert.True(st.MinWidth > 90, $"MinWidth {st.MinWidth}");
        Assert.True(st.Bounds.Width >= st.MinWidth - 0.5, $"width {st.Bounds.Width} < min {st.MinWidth}");
        Assert.True(combo.Bounds.Width > text + 40, $"combo {combo.Bounds.Width} vs text {text}");

        double before = st.MinWidth;
        items.Add(new Opt("A MUCH LONGER ENTRY NAME"));
        w.UpdateLayout();
        Assert.True(st.MinWidth > before + 20);
        w.Close();
    }

    [AvaloniaFact]
    public void TheApplicationIsNamedSambient()
        => Assert.Equal("Sambient", Avalonia.Application.Current!.Name);
}
