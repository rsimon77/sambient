using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Sambient.App.Tips;
using Sambient.Seq;
using Sambient.Seq.Import;

namespace Sambient.App.Views;

/// <summary>
/// "Import Ambient Ø preset": lists the patterns found in the chosen files (name, warnings) and lets the user choose the
/// target slots: the next free user slots (banks 5-8, INIT) or a fixed start bank / slot. Closes with an <see cref="ImportPlan"/> or null.
/// Pure view over <see cref="AmbientImportPlanner"/>; nothing is written here.
/// </summary>
public sealed class AmbientImportDialog : Window
{
    private readonly Project _project;
    private readonly List<(AmbientConversion Item, string Source, CheckBox Check)> _rows = [];
    private readonly RadioButton _nextFree, _startAt;
    private readonly ComboBox _bank, _slot;
    private readonly TextBlock _plan;
    private readonly Button _ok;
    public ImportPlan? CurrentPlan { get; private set; }

    public AmbientImportDialog(Project project, IReadOnlyList<AmbientFileResult> files)
    {
        _project = project;
        Title = files.Any(f => f.Pack != null) ? "Import preset pack" : "Import Ambient Ø preset";
        CanResize = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        Background = new SolidColorBrush(Color.Parse("#1e2128"));
        MinWidth = 520; MaxWidth = 680;
        var dim = new SolidColorBrush(Color.Parse("#aab0bd"));

        var list = new StackPanel { Spacing = 2 };
        int errors = 0;
        foreach (var f in files)
        {
            if (f.Pack != null)
            {
                foreach (var pp in f.Pack.Presets)
                {
                    var pcheck = new CheckBox { IsChecked = true, Content = $"{pp.Name,-8}", FontWeight = FontWeight.SemiBold, MinWidth = 120 };
                    pcheck.IsCheckedChanged += (_, _) => Refresh();
                    string pinfoText = string.Join("   ·   ", new[] { pp.Category, pp.Description }.Where(x => x.Length > 0));
                    var pinfo = new TextBlock { Text = pinfoText.Length > 0 ? pinfoText : f.Pack.Name, Foreground = dim, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 460 };
                    var prow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { pcheck, pinfo } };
                    ToolTip.SetTip(prow, $"{f.Pack.Name} ({f.Source})\n{pp.Category}  {string.Join(", ", pp.Tags)}\n{pp.Description}");
                    list.Children.Add(prow);
                    _rows.Add((new AmbientConversion { Palette = pp.Palette.Clone() }, f.Source, pcheck));
                }
                foreach (var w in f.Pack.Warnings)
                    list.Children.Add(new TextBlock { Text = $"⚠ {f.Source}: {w}", Foreground = new SolidColorBrush(Color.Parse("#ffcc80")), TextWrapping = TextWrapping.Wrap });
                continue;
            }
            if (f.Parsed == null)
            {
                errors++;
                list.Children.Add(new TextBlock { Text = $"⚠ {f.Source}: {f.Error}", Foreground = new SolidColorBrush(Color.Parse("#ff8a80")), TextWrapping = TextWrapping.Wrap });
                continue;
            }
            var conv = AmbientConverter.ToPalette(f.Parsed.Pattern);
            var all = f.Parsed.Warnings.Concat(conv.Warnings).ToList();
            var check = new CheckBox { IsChecked = true, Content = $"{f.Parsed.Pattern.Name,-8}", FontWeight = FontWeight.SemiBold, MinWidth = 120 };
            check.IsCheckedChanged += (_, _) => Refresh();
            var info = new TextBlock { Text = $"{f.Source}   ·   {all.Count} warning(s)", Foreground = dim, VerticalAlignment = VerticalAlignment.Center };
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { check, info } };
            ToolTip.SetTip(row, all.Count == 0 ? "No warnings." : string.Join("\n", all.Select(w => "\u2022 " + w)));
            list.Children.Add(row);
            _rows.Add((conv, f.Source, check));
        }
        var scroll = new ScrollViewer { Content = list, MaxHeight = 260, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
        Help.SetTopic(scroll, "ambimp.list");

        _nextFree = new RadioButton { Content = "Next free user slots (banks 5–8)", IsChecked = true, GroupName = "target" };
        _startAt = new RadioButton { Content = "Starting at bank / slot", GroupName = "target" };
        _bank = new ComboBox { ItemsSource = Enumerable.Range(1, PatternBank.Banks).Select(i => i.ToString()).ToList(), SelectedIndex = PatternBank.PresetBanks, MinWidth = 64 };
        _slot = new ComboBox { ItemsSource = Enumerable.Range(1, PatternBank.SlotsPerBank).Select(i => i.ToString("00")).ToList(), SelectedIndex = 0, MinWidth = 64 };
        Help.SetTopic(_nextFree, "ambimp.nextfree"); Help.SetTopic(_startAt, "ambimp.startat");
        Help.SetTopic(_bank, "ambimp.bank"); Help.SetTopic(_slot, "ambimp.slot");
        _nextFree.IsCheckedChanged += (_, _) => Refresh();
        _startAt.IsCheckedChanged += (_, _) => Refresh();
        _bank.SelectionChanged += (_, _) => Refresh();
        _slot.SelectionChanged += (_, _) => Refresh();
        var startRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(22, 0, 0, 0), Children = { new TextBlock { Text = "Bank", Foreground = dim, VerticalAlignment = VerticalAlignment.Center }, _bank, new TextBlock { Text = "Slot", Foreground = dim, VerticalAlignment = VerticalAlignment.Center }, _slot } };

        _plan = new TextBlock { Foreground = dim, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) };
        Help.SetTopic(_plan, "ambimp.plan");

        _ok = new Button { Content = "Import", MinWidth = 96, IsDefault = true, HorizontalContentAlignment = HorizontalAlignment.Center, Background = new SolidColorBrush(Color.Parse("#2e7d6b")), Foreground = Brushes.White };
        var cancel = new Button { Content = "Cancel", MinWidth = 96, IsCancel = true, HorizontalContentAlignment = HorizontalAlignment.Center };
        Help.SetTopic(_ok, "ambimp.ok"); Help.SetTopic(cancel, "ambimp.cancel");
        _ok.Click += (_, _) => Close(CurrentPlan);
        cancel.Click += (_, _) => Close(null);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0), Children = { cancel, _ok } };

        Content = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 6,
            Children =
            {
                new TextBlock { Text = Title, FontSize = 16, FontWeight = FontWeight.Bold },
                new TextBlock { Text = $"{_rows.Count} pattern(s) found" + (errors > 0 ? $", {errors} file(s) could not be read" : ""), Foreground = dim },
                scroll,
                new TextBlock { Text = "Target", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 8, 0, 0) },
                _nextFree, _startAt, startRow, _plan, buttons,
            },
        };
        KeyDown += (_, e) => { if (e.Key == Key.Escape) { Close(null); e.Handled = true; } };
        Refresh();
    }

    private void Refresh()
    {
        if (_plan == null) return;
        _bank.IsEnabled = _slot.IsEnabled = _startAt.IsChecked == true;
        var chosen = _rows.Where(r => r.Check.IsChecked == true).Select(r => r.Item).ToList();
        var mode = _startAt.IsChecked == true ? ImportTargetMode.StartingAt : ImportTargetMode.NextFree;
        CurrentPlan = AmbientImportPlanner.Plan(_project, chosen, mode, Math.Max(0, _bank.SelectedIndex), Math.Max(0, _slot.SelectedIndex));
        var p = CurrentPlan;
        var parts = p.Assignments.Take(8).Select(a => $"{PatternBank.SlotId(a.Bank, a.Slot)} {a.Name}{(a.Overwrites ? " (overwrites " + a.ExistingName + ")" : "")}");
        string text = p.Assignments.Count == 0 ? "Nothing selected." : string.Join("   ", parts) + (p.Assignments.Count > 8 ? $"   … +{p.Assignments.Count - 8}" : "");
        if (p.OverwriteCount > 0) text += $"\n{p.OverwriteCount} existing palette(s) will be overwritten.";
        if (p.NotPlaced > 0) text += $"\n{p.NotPlaced} pattern(s) will not fit (no free slot).";
        _plan.Text = text;
        _ok.IsEnabled = p.Assignments.Count > 0;
    }

    public async Task<ImportPlan?> ShowAsync(Window owner) => await ShowDialog<ImportPlan?>(owner);
}
