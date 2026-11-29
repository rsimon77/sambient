using Sambient.Audio;

namespace Sambient.Engine;

/// <summary>
/// Non-real-time controller of the audio INPUT for one engine: owns the input stream and its <see cref="InputRing"/>, attaches / detaches
/// the ring to the engine, and exposes the status for the UI. The input is OFF until <see cref="Start"/> is called (the app never listens by
/// default); every failure (no device, device busy, macOS microphone permission denied) ends up in <see cref="Status"/> /
/// <see cref="StatusText"/> and never affects the output stream. Level meters live on <see cref="AudioEngine.Line"/>.
/// </summary>
public sealed class LineInSession : IDisposable
{
    private readonly AudioEngine _engine;
    private readonly IAudioInput _input;
    private InputRing? _ring;

    /// <param name="input">The input backend (default: <see cref="PortAudioInput"/>); tests pass a fake.</param>
    public LineInSession(AudioEngine engine, IAudioInput? input = null)
    {
        _engine = engine;
        _input = input ?? new PortAudioInput();
    }

    /// <summary>Selectable input devices (empty when the system has none or PortAudio is unavailable).</summary>
    public IReadOnlyList<AudioDeviceInfo> GetDevices()
    {
        try { return _input.GetInputDevices(); } catch (Exception) { return Array.Empty<AudioDeviceInfo>(); }
    }

    public InputStatus Status => _input.Status;
    /// <summary>Message for the user: what is wrong and what to do about it (empty when fine).</summary>
    public string StatusText => _input.Status == InputStatus.Silent
        ? "The input delivers only silence. On macOS this usually means the microphone permission is denied: allow Microphone access for the app (or for the Terminal you start it from) in System Settings > Privacy & Security > Microphone, then select the input again."
        : _input.StatusText;
    public string DeviceName => _input.DeviceName;
    public bool IsOpen => _ring != null && _input.Status is InputStatus.Running or InputStatus.Silent;
    public long Underruns => _ring?.Underruns ?? 0;
    public long Overruns => _ring?.Overruns ?? 0;

    /// <summary>
    /// Opens the input stream on <paramref name="deviceId"/> (-1 = system default input) at the engine's sample rate and attaches it to the
    /// engine. Returns false (with <see cref="Status"/> / <see cref="StatusText"/> explaining) when it could not be started.
    /// </summary>
    public bool Start(int deviceId = -1, int framesPerBuffer = 256)
    {
        Stop();
        var ring = new InputRing(16384, Math.Max(768, 3 * framesPerBuffer));
        bool ok;
        try { ok = _input.Start(deviceId, _engine.SampleRate, framesPerBuffer, ring); }
        catch (Exception) { ok = false; }
        if (!ok) { _engine.AttachInput(null); return false; }
        _ring = ring;
        _engine.AttachInput(ring);
        return true;
    }

    public void Stop()
    {
        _engine.AttachInput(null);
        _input.Stop();
        _ring = null;
    }

    public void Dispose()
    {
        Stop();
        _input.Dispose();
    }
}
