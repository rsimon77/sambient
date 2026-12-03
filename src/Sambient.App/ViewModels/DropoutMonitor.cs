using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Sambient.Audio;

namespace Sambient.App.ViewModels;

/// <summary>
/// The output stream's glitch counters as UI text (AUDIO panel + status bar): dropouts since the stream was (re)opened or the counters
/// were reset, and the peak render time against the buffer period. Pure view model: <see cref="Update"/> polls an
/// <see cref="IAudioDiagnostics"/> from the UI timer, never from the audio thread.
/// </summary>
public sealed partial class DropoutMonitor : ObservableObject
{
    /// <summary>Late callbacks + driver underflows since the last reset.</summary>
    [ObservableProperty] private long _count;
    [ObservableProperty] private bool _hasDropouts;
    /// <summary>"No dropouts" or "3 dropouts (2 late, 1 underflow)".</summary>
    [ObservableProperty] private string _summaryText = "No dropouts";
    /// <summary>Short status bar badge, e.g. "⚠ 3 DROPOUTS" (only shown while <see cref="HasDropouts"/>).</summary>
    [ObservableProperty] private string _badgeText = "";
    /// <summary>"Peak render 2.1 ms of 10.7 ms (20 %)": how close the engine came to the buffer deadline.</summary>
    [ObservableProperty] private string _loadText = "";
    /// <summary>Peak render time as a fraction of the buffer period (1 = the deadline).</summary>
    [ObservableProperty] private double _peakLoad;

    public void Update(IAudioDiagnostics d, int framesPerBuffer, int sampleRate)
    {
        long late = d.LateCallbacks, under = d.Underflows;
        long n = late + under;
        Count = n;
        HasDropouts = n > 0;
        SummaryText = n == 0 ? "No dropouts"
            : $"{n} dropout{(n == 1 ? "" : "s")} ({late} late, {under} underflow{(under == 1 ? "" : "s")})";
        BadgeText = n == 0 ? "" : $"⚠ {n} DROPOUT{(n == 1 ? "" : "S")}";
        double period = sampleRate > 0 && framesPerBuffer > 0 ? framesPerBuffer * 1000.0 / sampleRate : 0;
        double peak = d.MaxRenderMs;
        PeakLoad = period > 0 ? peak / period : 0;
        LoadText = d.Callbacks == 0 || period <= 0 ? "Peak render: —"
            : string.Create(CultureInfo.InvariantCulture, $"Peak render {peak:0.0} ms of {period:0.0} ms ({PeakLoad * 100:0} %)");
    }
}
