namespace Sambient.Audio;

/// <summary>Glitch counters of an output stream (written by the audio thread, read by the UI).</summary>
public interface IAudioDiagnostics
{
    /// <summary>Callbacks where the driver reported an output underflow / priming problem.</summary>
    long Underflows { get; }
    /// <summary>Callbacks that arrived more than 1.5 buffer periods after the previous one (an audible dropout).</summary>
    long LateCallbacks { get; }
    long Callbacks { get; }
    /// <summary>Longest time spent rendering one buffer, in ms.</summary>
    double MaxRenderMs { get; }
    /// <summary>Longest gap between two callbacks, in ms.</summary>
    double MaxCallbackGapMs { get; }
    void ResetDiagnostics();
}

/// <summary>Chooses the output device at startup from the saved device name (names are stable across launches, ids are not).</summary>
public static class AudioDevicePicker
{
    /// <summary>
    /// The device named <paramref name="savedName"/> when it is present, otherwise the system default (or the first device).
    /// <paramref name="savedMissing"/> is true when a name was saved but no such device is connected now.
    /// </summary>
    public static AudioDeviceInfo? Pick(IReadOnlyList<AudioDeviceInfo> devices, string? savedName, out bool savedMissing)
    {
        savedMissing = false;
        if (!string.IsNullOrWhiteSpace(savedName))
        {
            var hit = devices.FirstOrDefault(d => d.Name == savedName);
            if (hit != null) return hit;
            savedMissing = true;
        }
        return devices.FirstOrDefault(d => d.IsDefault) ?? devices.FirstOrDefault();
    }
}
