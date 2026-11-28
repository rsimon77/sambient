using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Sambient.App.Tips;
using Sambient.Seq;

namespace Sambient.App.Views;

/// <summary>Small modal dialog that asks for a WAVE name (4..8 characters of A-Z 0-9 . -). Closes with the name, "" (reset) or null (cancel).</summary>
public sealed class RenameWaveDialog : Window
{
    private readonly TextBox _box;
    private readonly TextBlock _hint;
    private readonly Button _ok;

    public RenameWaveDialog(int wave, string defaultName, string current)
    {
        Title = "Rename WAVE";
        CanResize = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        Background = new SolidColorBrush(Color.Parse("#1e2128"));
        MinWidth = 360;

        _box = new TextBox
        {
            Text = current.Length > 0 ? current : defaultName,
            MaxLength = Project.WaveNameMaxLength,
            FontFamily = new FontFamily("Menlo, Consolas, monospace"),
            Watermark = "NAME",
            Margin = new Thickness(0, 10, 0, 0),
        };
        Help.SetTopic(_box, "wave.rename.input");
        _hint = new TextBlock { Foreground = new SolidColorBrush(Color.Parse("#aab0bd")), FontSize = 11, Margin = new Thickness(0, 6, 0, 0), TextWrapping = TextWrapping.Wrap };
        _ok = new Button { Content = "OK", MinWidth = 80, IsDefault = true, HorizontalContentAlignment = HorizontalAlignment.Center };
        var reset = new Button { Content = "Reset name", MinWidth = 96, HorizontalContentAlignment = HorizontalAlignment.Center };
        var cancel = new Button { Content = "Cancel", MinWidth = 80, IsCancel = true, HorizontalContentAlignment = HorizontalAlignment.Center };
        _ok.Click += (_, _) => Commit();
        reset.Click += (_, _) => Close("");
        cancel.Click += (_, _) => Close(null);
        _box.TextChanged += (_, _) => Validate();
        _box.KeyDown += (_, e) => { if (e.Key == Key.Enter) { Commit(); e.Handled = true; } };
        KeyDown += (_, e) => { if (e.Key == Key.Escape) { Close(null); e.Handled = true; } };
        Opened += (_, _) => { _box.Focus(); _box.SelectAll(); };

        Content = new StackPanel
        {
            Margin = new Thickness(24),
            Children =
            {
                new TextBlock { Text = $"Rename WAVE {wave}", FontSize = 16, FontWeight = FontWeight.Bold },
                _box, _hint,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0),
                    Children = { reset, cancel, _ok },
                },
            },
        };
        Validate();
    }

    private void Validate()
    {
        string t = (_box.Text ?? "").ToUpperInvariant();
        if (_box.Text != t) { _box.Text = t; _box.CaretIndex = t.Length; }
        bool ok = Project.NormalizeWaveName(t) != null;
        _ok.IsEnabled = ok;
        _hint.Text = ok ? "A–Z, 0–9, . and - (4–8 characters)" : "Need 4–8 characters: A–Z, 0–9, . and -";
    }

    private void Commit()
    {
        if (Project.NormalizeWaveName(_box.Text) is { } n) Close(n);
    }

    public async Task<string?> ShowAsync(Window owner) => await ShowDialog<string?>(owner);
}
