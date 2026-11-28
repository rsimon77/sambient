using PortAudioSharp;
using PAStream = PortAudioSharp.Stream;

namespace Sambient.Audio;

/// <summary>
/// PortAudio (CoreAudio on macOS) capture stream. A separate input-only stream keeps the output alive when the input is missing, busy,
/// or blocked by the system (macOS microphone permission). The callback converts to stereo (mono duplicated, extra channels ignored),
/// optionally converts the sample rate (linear interpolation), and writes into the <see cref="InputRing"/>; it allocates nothing and takes no locks.
///
/// macOS microphone permission. A process that opens an input stream triggers the system's microphone prompt for the "responsible"
/// process: for <c>dotnet run</c> / a console launch that is the TERMINAL app (it needs Microphone access in System Settings > Privacy &amp;
/// Security), for a bundled .app it is the app itself, which then must carry <c>NSMicrophoneUsageDescription</c> in Info.plist (without it
/// macOS terminates the process or silently feeds zeros). When the permission is denied PortAudio still opens the stream and calls back
/// normally, but every sample is exactly 0: <see cref="Status"/> reports <see cref="InputStatus.Silent"/> after <see cref="SilentThresholdSeconds"/>.
/// </summary>
public sealed class PortAudioInput : IAudioInput
{
    public const double SilentThresholdSeconds = 2.0;
    private const int Slice = 1024;           // input frames converted per step (scratch size)

    private PAStream? _stream;
    private PAStream.Callback? _native;
    private InputRing? _ring;
    private bool _disposed;
    private int _channels, _devRate, _outRate;
    private float[] _scratch = Array.Empty<float>();
    private double _phase;                    // resampler: fractional read position relative to _prev
    private float _prevL, _prevR;
    private long _silentFrames;               // consecutive all-zero frames (audio thread writes, UI reads)
    private InputStatus _status = InputStatus.Closed;
    private string _statusText = "";

    public PortAudioInput() { PortAudioRuntime.Acquire(); }

    public string StatusText => _statusText;
    public string DeviceName { get; private set; } = "";
    public int DeviceChannels => _channels;
    public int DeviceSampleRate => _devRate;
    public double SilentSeconds => _devRate > 0 ? Interlocked.Read(ref _silentFrames) / (double)_devRate : 0.0;

    public InputStatus Status
    {
        get
        {
            var s = _status;
            return s == InputStatus.Running && SilentSeconds >= SilentThresholdSeconds ? InputStatus.Silent : s;
        }
    }

    public IReadOnlyList<AudioDeviceInfo> GetInputDevices()
    {
        var list = new List<AudioDeviceInfo>();
        int def = SafeDefaultInput();
        for (int i = 0; i < PortAudio.DeviceCount; i++)
        {
            var info = PortAudio.GetDeviceInfo(i);
            if (info.maxInputChannels <= 0) continue;
            list.Add(new AudioDeviceInfo(i, info.name, info.defaultSampleRate, info.maxInputChannels, i == def));
        }
        return list;
    }

    private static int SafeDefaultInput()
    {
        try { return PortAudio.DefaultInputDevice; } catch (Exception) { return -1; }
    }

    public bool Start(int deviceId, int sampleRate, int framesPerBuffer, InputRing ring)
    {
        Stop();
        ArgumentNullException.ThrowIfNull(ring);
        try
        {
            if (deviceId < 0) deviceId = SafeDefaultInput();
            if (deviceId < 0 || deviceId >= PortAudio.DeviceCount || PortAudio.GetDeviceInfo(deviceId).maxInputChannels <= 0)
            {
                return Fail(InputStatus.NoDevice, "No audio input device found. Connect a microphone or an audio interface and select it.");
            }
            var info = PortAudio.GetDeviceInfo(deviceId);
            DeviceName = info.name;
            _channels = Math.Clamp(info.maxInputChannels, 1, 2);
            _ring = ring;
            _outRate = sampleRate;
            _silentFrames = 0;

            Exception? first = null;
            foreach (int rate in RatesToTry(sampleRate, info.defaultSampleRate))
            {
                try
                {
                    var p = new StreamParameters
                    {
                        device = deviceId,
                        channelCount = _channels,
                        sampleFormat = SampleFormat.Float32,
                        suggestedLatency = Math.Max(info.defaultLowInputLatency, 3.0 * framesPerBuffer / rate),
                        hostApiSpecificStreamInfo = IntPtr.Zero,
                    };
                    _devRate = rate;
                    _phase = 0; _prevL = _prevR = 0;
                    _scratch = new float[(int)Math.Ceiling(Slice * (double)sampleRate / rate + 4) * 2];
                    _native = OnCallback;
                    _stream = new PAStream(p, null, rate, (uint)framesPerBuffer, StreamFlags.ClipOff, _native, IntPtr.Zero);
                    _stream.Start();
                    _status = InputStatus.Running;
                    _statusText = rate == sampleRate ? "" : $"Input runs at {rate} Hz and is converted to {sampleRate} Hz.";
                    return true;
                }
                catch (Exception e) { first ??= e; DisposeStream(); }
            }
            return Fail(InputStatus.Failed, $"Cannot open input \"{info.name}\": {first?.Message ?? "unknown error"}. On macOS check System Settings > Privacy & Security > Microphone.");
        }
        catch (Exception e)
        {
            return Fail(InputStatus.Failed, "Audio input error: " + e.Message);
        }
    }

    private static IEnumerable<int> RatesToTry(int wanted, double deviceDefault)
    {
        yield return wanted;
        int d = (int)Math.Round(deviceDefault);
        if (d > 0 && d != wanted) yield return d;
    }

    private bool Fail(InputStatus s, string text)
    {
        _status = s; _statusText = text;
        return false;
    }

    public void Stop()
    {
        DisposeStream();
        _ring = null;
        _status = InputStatus.Closed;
        _statusText = "";
    }

    private void DisposeStream()
    {
        var s = _stream;
        _stream = null;
        if (s == null) return;
        try { s.Stop(); } catch (Exception) { }
        try { s.Dispose(); } catch (Exception) { }
        _native = null;
    }

    private unsafe StreamCallbackResult OnCallback(
        IntPtr input, IntPtr output, uint frameCount,
        ref StreamCallbackTimeInfo timeInfo, StreamCallbackFlags statusFlags, IntPtr userData)
    {
        var ring = _ring;
        if (ring == null || input == IntPtr.Zero) return StreamCallbackResult.Continue;
        int ch = _channels, total = (int)frameCount;
        var src = new ReadOnlySpan<float>((void*)input, total * ch);
        bool any = false;
        int done = 0;
        while (done < total)
        {
            int n = Math.Min(Slice, total - done);
            var s = src.Slice(done * ch, n * ch);
            foreach (float v in s) if (v != 0f) { any = true; break; }
            if (_devRate == _outRate)
            {
                // direct: expand to stereo into the scratch (sized for Slice frames at least)
                var sc = _scratch.AsSpan(0, n * 2);
                for (int i = 0; i < n; i++)
                {
                    float l = s[i * ch], r = ch > 1 ? s[i * ch + 1] : l;
                    sc[2 * i] = l; sc[2 * i + 1] = r;
                }
                ring.Write(sc, n);
            }
            else ring.Write(_scratch, Convert(s, n, ch));
            done += n;
        }
        if (any) Interlocked.Exchange(ref _silentFrames, 0);
        else Interlocked.Add(ref _silentFrames, total);
        return StreamCallbackResult.Continue;
    }

    /// <summary>Linear-interpolating rate conversion (device rate -> engine rate) of one slice into the scratch; returns the frames produced.</summary>
    private int Convert(ReadOnlySpan<float> s, int n, int ch)
    {
        double step = (double)_devRate / _outRate;      // input frames per output frame
        int outN = 0, cap = _scratch.Length / 2;
        double pos = _phase;                            // position relative to the frame before s[0] (= _prev) at index -1
        while (outN < cap)
        {
            int i1 = (int)Math.Floor(pos);              // frame index of the lower neighbour, -1 = _prev
            if (i1 + 1 >= n) break;
            double f = pos - i1;
            float l0, r0, l1, r1;
            if (i1 < 0) { l0 = _prevL; r0 = _prevR; } else { l0 = s[i1 * ch]; r0 = ch > 1 ? s[i1 * ch + 1] : l0; }
            l1 = s[(i1 + 1) * ch]; r1 = ch > 1 ? s[(i1 + 1) * ch + 1] : l1;
            _scratch[2 * outN] = (float)(l0 + (l1 - l0) * f);
            _scratch[2 * outN + 1] = (float)(r0 + (r1 - r0) * f);
            outN++;
            pos += step;
        }
        _phase = pos - n;
        _prevL = s[(n - 1) * ch]; _prevR = ch > 1 ? s[(n - 1) * ch + 1] : _prevL;
        return outN;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
        PortAudioRuntime.Release();
    }
}
