namespace Sambient.Audio;

/// <summary>Health of the input stream, for the UI.</summary>
public enum InputStatus
{
    /// <summary>No input stream (the default: the app never listens until the user picks an input).</summary>
    Closed,
    /// <summary>Stream running and delivering audio.</summary>
    Running,
    /// <summary>The system has no input device (e.g. a Mac mini without a microphone and nothing plugged in).</summary>
    NoDevice,
    /// <summary>The stream could not be opened / started (see <see cref="IAudioInput.StatusText"/>).</summary>
    Failed,
    /// <summary>The stream runs but delivers nothing but digital silence: on macOS this is the signature of a denied microphone permission.</summary>
    Silent,
}

/// <summary>Capture side of the audio I/O: one input stream feeding an <see cref="InputRing"/> with stereo frames at the engine rate.</summary>
public interface IAudioInput : IDisposable
{
    IReadOnlyList<AudioDeviceInfo> GetInputDevices();

    /// <summary>
    /// Opens (and starts) the input stream. <paramref name="deviceId"/> -1 = the system default input. Never throws for device problems:
    /// the result is in <see cref="Status"/> / <see cref="StatusText"/>. Mono devices are duplicated to both channels. When the device cannot run at
    /// <paramref name="sampleRate"/> it is opened at its own rate and converted (linear interpolation) on the way into the ring.
    /// </summary>
    bool Start(int deviceId, int sampleRate, int framesPerBuffer, InputRing ring);
    void Stop();

    InputStatus Status { get; }
    /// <summary>Human-readable status / error message (empty when everything is fine).</summary>
    string StatusText { get; }
    string DeviceName { get; }
    int DeviceChannels { get; }
    /// <summary>Rate the device actually runs at (differs from the engine rate when converted).</summary>
    int DeviceSampleRate { get; }
    /// <summary>Seconds of uninterrupted digital silence at the end of the stream so far (0 when there is signal).</summary>
    double SilentSeconds { get; }
}
