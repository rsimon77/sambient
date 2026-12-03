using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Sambient.App.FxChain;
using Sambient.App.ViewModels;

namespace Sambient.App.Views;

/// <summary>Clicks on the FX chain strip: the view model acts (layer / drawer), the window flashes the matching FX row section.</summary>
public partial class MainWindow
{
    private static readonly IBrush FlashBrush = new SolidColorBrush(Color.Parse("#ffb454"));
    private readonly Dictionary<Border, (IBrush? Brush, DispatcherTimer Timer)> _flashing = new();

    private void OnFxBlockClicked(FxBlock block)
    {
        if (DataContext is not MainViewModel vm) return;
        var target = vm.ClickFxBlock(block) switch
        {
            FxChainFocus.Reverb => FxReverbSection,
            FxChainFocus.Grain => FxGrainSection,
            FxChainFocus.MasterFx => FxMasterSection,
            FxChainFocus.Pattern => FxPatternSection,
            _ => null,
        };
        if (target != null) Flash(target);
    }

    /// <summary>Highlights a section outline for ~0.8 s (restores the previous brush afterwards).</summary>
    private void Flash(Border b)
    {
        if (_flashing.TryGetValue(b, out var running)) { running.Timer.Stop(); b.BorderBrush = running.Brush; _flashing.Remove(b); }
        var old = b.BorderBrush;
        b.BorderBrush = FlashBrush;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
        _flashing[b] = (old, timer);
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            b.BorderBrush = old;
            _flashing.Remove(b);
        };
        timer.Start();
    }
}
