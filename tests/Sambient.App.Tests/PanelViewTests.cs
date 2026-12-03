using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Sambient.App.Controls;
using Sambient.App.Tips;
using Sambient.App.ViewModels;
using Sambient.App.Views;
using Xunit;
using Ctl = Avalonia.Controls.Control;

namespace Sambient.App.Tests;

/// <summary>The MIDI and SAMPLING panels hosted in a window: they build, bind, and every interactive control has a tooltip topic.</summary>
[Collection("headless-ui")]
public class PanelViewTests
{
    private sealed class Host : IDisposable
    {
        private readonly string _sandbox = Path.Combine(Path.GetTempPath(), "sambient-panels-" + Guid.NewGuid().ToString("N"));
        private readonly Dictionary<string, string?> _old = new();
        public MainViewModel Vm { get; }
        public Window Window { get; }

        public Host(Func<Ctl> panel)
        {
            foreach (var (k, v) in new[] { ("SAMBIENT_DATA_DIR", Path.Combine(_sandbox, "data")), ("SAMBIENT_PROJECTS_DIR", Path.Combine(_sandbox, "Documents")) })
            {
                _old[k] = Environment.GetEnvironmentVariable(k);
                Environment.SetEnvironmentVariable(k, v);
            }
            Vm = new MainViewModel();
            Vm.MasterKnob.Value = 0;
            // borrow the main window's styles (segmented lists, entry tooltips) so the panel renders as it will inside the main layout
            var main = new MainWindow();
            Window = new Window { DataContext = Vm, Width = 1100, Height = 700 };
            foreach (var s in main.Styles.ToList()) { main.Styles.Remove(s); Window.Styles.Add(s); }
            Window.Content = new ScrollViewer { Content = panel() };
            Window.Show();
            for (int i = 0; i < 3; i++) Window.UpdateLayout();
        }

        public void Dispose()
        {
            Window.Close();
            Vm.Dispose();
            foreach (var (k, v) in _old) Environment.SetEnvironmentVariable(k, v);
            try { Directory.Delete(_sandbox, true); } catch { /* best effort */ }
        }
    }

    private static bool IsInteractive(Ctl c)
    {
        switch (c)
        {
            case RepeatButton: return false;
            case Button or ToggleButton or ComboBox or NumericUpDown or Knob or TextBox: break;
            case ListBoxItem lbi when lbi.GetVisualAncestors().OfType<ListBox>().FirstOrDefault()?.Classes.Contains("seg") == true: break;
            default: return false;
        }
        foreach (var a in c.GetVisualAncestors()) if (a is NumericUpDown or ComboBox or Button or ToggleButton or Knob) return false;
        return true;
    }

    private static List<string> Untipped(Host h, int minimum)
    {
        var bad = new List<string>();
        int n = 0;
        foreach (var c in h.Window.GetVisualDescendants().OfType<Ctl>())
        {
            if (!c.IsEffectivelyVisible || !IsInteractive(c)) continue;
            n++;
            string? id = Help.TopicOf(c);
            if (ToolTip.GetTip(c) is not HelpTip || string.IsNullOrWhiteSpace(id) || !HelpTexts.Contains(id))
                bad.Add($"{c.GetType().Name} '{(c as ContentControl)?.Content ?? (c as Knob)?.Label}' topic='{id}'");
        }
        Assert.True(n >= minimum, $"only {n} interactive controls found");
        return bad;
    }

    [AvaloniaFact]
    public void Sampling_panel_builds_and_every_control_has_a_tooltip()
    {
        using var h = new Host(() => new SamplingPanel());
        Assert.Equal(4, h.Window.GetVisualDescendants().OfType<Knob>().Count());
        var bad = Untipped(h, 25);
        Assert.True(bad.Count == 0, string.Join("\n", bad));
        Assert.False(h.Vm.SamplingUi.IsInputOn);                          // opening the tab never starts the input
    }

    [AvaloniaFact]
    public void Midi_panel_builds_and_every_control_has_a_tooltip()
    {
        using var h = new Host(() => new MidiPanel());
        h.Vm.MidiUi.SelectedClockSource = h.Vm.MidiUi.ClockSources[1];
        for (int i = 0; i < 3; i++) h.Window.UpdateLayout();
        var bad = Untipped(h, 15);
        Assert.True(bad.Count == 0, string.Join("\n", bad));
    }
}
