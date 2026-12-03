using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Sambient.App.Tips;
using Sambient.Seq;

namespace Sambient.App.Views;

/// <summary>Small modal dialog that asks for a layer preset name (up to <see cref="LayerPresetLibrary.NameMax"/> characters). Closes with the name or null (cancel).</summary>
public sealed class PresetNameDialog : Window
{
    private readonly TextBox _box;
    private readonly Button _ok;

    public PresetNameDialog(string heading, string current, string? note = null)
    {
        Title = heading;
        CanResize = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        Background = new SolidColorBrush(Color.Parse("#1e2128"));
        MinWidth = 380;

        _box = new TextBox { Text = current, MaxLength = LayerPresetLibrary.NameMax, Watermark = "PRESET NAME", Margin = new Thickness(0, 10, 0, 0) };
        Help.SetTopic(_box, "preset.name.input");
        _ok = new Button { Content = "OK", MinWidth = 80, IsDefault = true, HorizontalContentAlignment = HorizontalAlignment.Center };
        var cancel = new Button { Content = "Cancel", MinWidth = 80, IsCancel = true, HorizontalContentAlignment = HorizontalAlignment.Center };
        _ok.Click += (_, _) => Commit();
        cancel.Click += (_, _) => Close(null);
        _box.TextChanged += (_, _) => _ok.IsEnabled = LayerPresetLibrary.NormalizeName(_box.Text).Length > 0;
        _box.KeyDown += (_, e) => { if (e.Key == Key.Enter) { Commit(); e.Handled = true; } };
        KeyDown += (_, e) => { if (e.Key == Key.Escape) { Close(null); e.Handled = true; } };
        Opened += (_, _) => { _box.Focus(); _box.SelectAll(); };
        _ok.IsEnabled = LayerPresetLibrary.NormalizeName(current).Length > 0;

        var panel = new StackPanel { Margin = new Thickness(24) };
        panel.Children.Add(new TextBlock { Text = heading, FontSize = 16, FontWeight = FontWeight.Bold });
        panel.Children.Add(_box);
        panel.Children.Add(new TextBlock
        {
            Text = note ?? "Saved in your preset library (all projects). A user preset with the same name is replaced.",
            Foreground = new SolidColorBrush(Color.Parse("#aab0bd")), FontSize = 11, Margin = new Thickness(0, 6, 0, 0), TextWrapping = TextWrapping.Wrap,
        });
        panel.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0),
            Children = { cancel, _ok },
        });
        Content = panel;
    }

    private void Commit()
    {
        string n = LayerPresetLibrary.NormalizeName(_box.Text);
        if (n.Length > 0) Close(n);
    }

    public async Task<string?> ShowAsync(Window owner) => await ShowDialog<string?>(owner);
}
