using Sambient.Dsp.Noise;

namespace Sambient.Seq;

/// <summary>
/// A user noise sample as stored in a project: 16-bit PCM, mono (<see cref="Right"/> is null) or stereo. 8 s of stereo at 32 kHz is
/// about 1 MB in memory and ~1.4 MB as base64 in the project file (identical channels are stored once).
/// </summary>
public sealed class UserSample
{
    public UserSample(string name, int sampleRate, short[] left, short[]? right)
    {
        Name = SampleNames.Normalize(name); SampleRate = sampleRate; Left = left; Right = right;
    }

    public string Name { get; }
    public int SampleRate { get; }
    public short[] Left { get; }
    /// <summary>Null = mono (right channel equals left).</summary>
    public short[]? Right { get; }
    public int Frames => Left.Length;

    /// <summary>Quantises a slot sample to 16 bit (the hardware format).</summary>
    public static UserSample From(NoiseSample s)
    {
        int n = Math.Min(s.Left.Length, s.Right.Length);
        var l = new short[n]; var r = new short[n];
        bool same = true;
        for (int i = 0; i < n; i++)
        {
            l[i] = WavFile.ToPcm16(s.Left[i]); r[i] = WavFile.ToPcm16(s.Right[i]);
            if (l[i] != r[i]) same = false;
        }
        return new UserSample(s.Name, s.SampleRate, l, same ? null : r);
    }

    public NoiseSample ToNoiseSample()
    {
        var l = new float[Left.Length];
        for (int i = 0; i < l.Length; i++) l[i] = Left[i] * (1f / 32768f);
        float[] r;
        if (Right == null) r = (float[])l.Clone();
        else { r = new float[l.Length]; for (int i = 0; i < r.Length; i++) r[i] = Right[i] * (1f / 32768f); }
        return new NoiseSample(Name, SampleRate, l, r);
    }
}

/// <summary>
/// Keeps a <see cref="NoiseBank"/> and a <see cref="Project"/> in step: user samples that appear in the bank (recorded, imported, renamed)
/// are stored in the project (which becomes dirty), reverting a slot to its factory texture removes the project's override, and
/// <see cref="Bind"/> makes the bank show exactly what a project contains (its own samples, factory textures elsewhere).
/// </summary>
public sealed class SampleSync : IDisposable
{
    private readonly NoiseBank _bank;
    private Project? _project;
    private int _applying;

    public SampleSync(NoiseBank bank)
    {
        _bank = bank;
        _bank.SlotChanged += OnSlotChanged;
    }

    public Project? Project => _project;

    /// <summary>Makes <paramref name="project"/> the current project: slots with a user sample get it, all other slots return to the factory texture.</summary>
    public void Bind(Project? project)
    {
        _project = project;
        if (project == null) return;
        Interlocked.Increment(ref _applying);
        try
        {
            for (int slot = 1; slot <= NoiseBank.SlotCount; slot++)
            {
                var u = project.GetUserSample(slot);
                if (u != null) _bank.Set(slot, u.ToNoiseSample());
                else if (_bank.IsUser(slot)) _bank.RevertToFactory(slot);
            }
        }
        finally { Interlocked.Decrement(ref _applying); }
    }

    private void OnSlotChanged(int slot)
    {
        var p = _project;
        if (p == null || Volatile.Read(ref _applying) != 0) return;
        var s = _bank.IsUser(slot) ? _bank.Get(slot) : null;
        p.SetUserSample(slot, s == null ? null : UserSample.From(s));
    }

    public void Dispose() => _bank.SlotChanged -= OnSlotChanged;
}
