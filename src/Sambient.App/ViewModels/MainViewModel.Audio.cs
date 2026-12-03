using CommunityToolkit.Mvvm.Input;

namespace Sambient.App.ViewModels;

/// <summary>Output-stream diagnostics: dropout counters and peak render load (AUDIO panel, status bar badge).</summary>
public partial class MainViewModel
{
    /// <summary>Appended to the audio status line (e.g. the saved output device is not connected).</summary>
    private string _deviceNote = "";
    private int _dropoutTick;

    public DropoutMonitor Dropouts { get; } = new();

    private void TickDropouts()
    {
        if (++_dropoutTick % 15 != 0) return;            // twice a second is plenty
        Dropouts.Update(_audio, _audio.FramesPerBuffer, _audio.SampleRate);
    }

    /// <summary>Zeroes the dropout counters and the peak render time.</summary>
    [RelayCommand]
    private void ResetDropouts()
    {
        _audio.ResetDiagnostics();
        Dropouts.Update(_audio, _audio.FramesPerBuffer, _audio.SampleRate);
    }
}
