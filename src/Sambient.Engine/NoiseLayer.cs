using Sambient.Dsp.Envelopes;
using Sambient.Dsp.Filters;
using Sambient.Dsp.Noise;
using Sambient.Dsp.Params;

namespace Sambient.Engine;

/// <summary>
/// Layer 4: the NOISE / sampler layer, 8 voices. Each voice mixes a stereo <see cref="SamplePlayer"/> with white noise;
/// HARMONIC is the balance (0 = white noise only, 63.5 = equal-power centre, 127 = sample only). WAVE selects the sample
/// slot 1..8 (built in the background by the <see cref="NoiseBank"/>; until it is ready only the white noise sounds),
/// <see cref="ParamId.NoisePlayMode"/> selects LOOP / SHOT. Then the same SVF + AR + level + pan as the synth layers.
///
/// Pitch: MIDI note 60 (C4) plays the sample at its original pitch, other keys transpose
/// (see <see cref="PlaybackRate"/>); white noise is not pitched.
///
/// LN.IN (WAVE 9): the layer's source is the LINE INPUT instead of the sample voices. It behaves like a drone with a continuously open
/// gate: the line input (after LINE IN GAIN / MONO) runs through the layer's SVF, AR envelope, LEVEL, PAN and the LFO destinations
/// CUTOFF / RESO / PAN / LEVEL / sends; the AR envelope opens (ATTACK) when LN.IN is selected and closes (RELEASE) when another WAVE is
/// selected. As on the hardware, the keyboard / sequencer notes, HARMONIC (balance) and the pitch related modulation (TUNE, HARMONIC,
/// BALANCE, DETUNE, MOD RATE / DEPTH, OSC LEVEL) have no effect while LN.IN is selected; notes are ignored. While the layer takes over the
/// input, the engine mutes the direct line mix so the input is not heard twice (see <see cref="AudioEngine"/>).
/// </summary>
public sealed class NoiseLayer : ILayer, IVoiceSink, IModulatedLayer
{
    public const int VoiceCount = 8;
    public const int SubBlock = 32;
    public const int RootNote = 60;
    public const float VoiceMixScale = 0.5f;

    private readonly int _index;
    private readonly float _fs;
    private readonly ParameterStore _params;
    private readonly NoiseBank _bank;
    private readonly NoiseVoice[] _voices = new NoiseVoice[VoiceCount];
    private readonly float[] _mixL = new float[SubBlock];
    private readonly float[] _mixR = new float[SubBlock];
    private readonly LayerModulation _mod;
    internal LayerModulation Mod => _mod;
    LayerModulation IModulatedLayer.Mod => _mod;

    private SmoothedValue _balance, _cutoff, _reso, _level, _pan, _bend;
    private NoiseSample? _sample;
    private float _attackKnob = -1, _releaseKnob = -1;
    private long _age;
    private bool _sustain;
    private float _bendTarget;
    private readonly VoiceModeController _ctl;
    private SamplePlayMode _mode = SamplePlayMode.Loop;

    // ---- LN.IN source ----
    private readonly LineInput? _line;
    private readonly VoiceModulator _lineVm;
    private StateVariableFilter _lineFl, _lineFr;
    private ArEnvelope _lineEnv;
    private bool _lineOn, _lineLatch, _lineNotify, _lineInit;
    private float _lnPl, _lnPr, _attackMs, _releaseMs;

    private FilterMode _filter;
    private float _octaveSemis, _bendRange;
    private readonly Tuning _tuning = new(semitoneOnly: true);
    private float _gPrev = -1f;        // output gain at the end of the previous sub-block (-1 = none yet)
    private SmoothedValue _tuneAll;      // TUNE ALL in cents (smoothed, no zipper)
    private SmoothedValue _octave;       // OCTAVE in semitones: a 5 ms phase-continuous ramp instead of an instant pitch step

    public int Index => _index;
    public int ActiveVoices { get; private set; }
    internal NoiseVoice[] VoicesForTest => _voices;
    public NoiseSample? CurrentSample => _sample;

    /// <summary>True while WAVE selects LN.IN (the line input) instead of a sample slot.</summary>
    public bool IsLineSource => _params.Get(_index, ParamId.Wave) >= ParamTable.LineInWave - 0.5f;

    /// <summary>True while the LN.IN source is sounding (selected, or still releasing after another WAVE was selected).</summary>
    public bool LineSourceActive => _lineOn || _lineEnv.IsActive;

    public NoiseLayer(int index, float sampleRate, ParameterStore parameters, NoiseBank bank, LineInput? line = null)
    {
        _index = index; _fs = sampleRate; _params = parameters; _bank = bank; _line = line;
        _lineVm = new VoiceModulator(sampleRate, 0x1111u);
        _lineFl = new StateVariableFilter(sampleRate); _lineFr = new StateVariableFilter(sampleRate);
        _lineEnv = new ArEnvelope(sampleRate);
        _ctl = new VoiceModeController(parameters, index, sampleRate, this, unisonSupported: false);
        _mod = new LayerModulation(index, sampleRate, parameters);
        for (int i = 0; i < VoiceCount; i++) { _voices[i] = new NoiseVoice(sampleRate, i); _voices[i].Tuning = _tuning; }
        _balance = new SmoothedValue(parameters.Get(index, ParamId.Harmonic), sampleRate, 15f);
        _cutoff = new SmoothedValue(parameters.Get(index, ParamId.Cutoff), sampleRate, 15f);
        _reso = new SmoothedValue(parameters.Get(index, ParamId.Resonance), sampleRate, 15f);
        _level = new SmoothedValue(parameters.Get(index, ParamId.Level), sampleRate, 20f);
        _pan = new SmoothedValue(parameters.Get(index, ParamId.Pan), sampleRate, 20f);
        _bend = new SmoothedValue(0f, sampleRate, 8f);
        _tuneAll = new SmoothedValue(parameters.Get(GlobalParamId.TuneAllCents), sampleRate, 25f);
        _octave = new SmoothedValue(12f * parameters.Get(index, ParamId.Octave), sampleRate, 5f);
        UpdateParams();
    }

    /// <summary>
    /// Playback ratio relative to the sample's ORIGINAL pitch including sample-rate conversion:
    /// <c>sample.SampleRate / outputRate × 2^(semitones/12)</c>, <paramref name="srcRatio"/> = sample.SampleRate / outputRate,
    /// <paramref name="semitones"/> = note − 60 + octave×12 + bend.
    /// </summary>
    public static double PlaybackRate(double srcRatio, double semitones) => srcRatio * Math.Pow(2.0, semitones / 12.0);

    /// <summary>Same as <see cref="PlaybackRate(double,double)"/> from raw sample rates.</summary>
    public static double PlaybackRate(int sampleRate, int outputRate, double semitones)
        => PlaybackRate((double)sampleRate / outputRate, semitones);

    // ---------------------------------------------------------------- events
    // Note logic (voice modes, HOLD, sustain bookkeeping for the single-voice modes) lives in VoiceModeController; the
    // IVoiceSink methods below do the actual voice work.

    public void NoteOn(int note, int velocity)
    {
        if (IsLineSource) return;       // LN.IN: the keyboard is disabled
        if (velocity <= 0) velocity = (int)MathF.Round(_params.Get(_index, ParamId.Velocity));
        _ctl.NoteOn(note, velocity);
    }

    public void NoteOff(int note) => _ctl.NoteOff(note);

    /// <summary>HOLD: latch the key, or release it when it is already latched.</summary>
    public void HoldToggle(int note, int velocity)
    {
        if (IsLineSource) return;
        if (velocity <= 0) velocity = (int)MathF.Round(_params.Get(_index, ParamId.Velocity));
        _ctl.HoldToggle(note, velocity);
    }

    /// <summary>Releases all latched (HOLD) keys of this layer.</summary>
    public void ClearHolds() => _ctl.ClearHolds();

    public void AllNotesOff() => _ctl.AllNotesOff();

    /// <summary>Test/diagnostic: the note logic of this layer.</summary>
    public VoiceModeController Modes => _ctl;

    void IVoiceSink.ReleaseAll()
    {
        foreach (var v in _voices)
            if (v.Active && (v.Gate || v.SustainDeferred)) v.Release();
    }

    void IVoiceSink.PolyOn(int note, int velocity)
    {
        long age = ++_age;

        NoiseVoice v = null!;
        bool found = false;
        foreach (var c in _voices)
            if (c.Active && c.Note == note) { v = c; found = true; break; }
        if (found) { Plain(v); v.Retrigger(velocity, age); return; }

        foreach (var c in _voices)
            if (!c.Active) { v = c; found = true; break; }
        if (found) { Plain(v); v.Start(_sample, note, velocity, age); return; }

        // steal: oldest releasing, else oldest held (never a voice that is already waiting for a steal if avoidable)
        NoiseVoice? best = null;
        foreach (var c in _voices)
            if (c.IsReleasing && (best == null || c.Age < best.Age)) best = c;
        if (best == null)
            foreach (var c in _voices)
                if (!c.Pending && (best == null || c.Age < best.Age)) best = c;
        if (best == null)
            foreach (var c in _voices)
                if (best == null || c.Age < best.Age) best = c;
        Plain(best!);
        best!.Steal(note, velocity, age);
    }

    /// <summary>Clears unison / glide leftovers so a plain voice sounds normal.</summary>
    private static void Plain(NoiseVoice v) { v.DetuneOffsetCents = 0f; v.PanSpread = 0f; v.GlideMs = 0f; }

    void IVoiceSink.PolyOff(int note)
    {
        foreach (var v in _voices)
        {
            if (!v.Active || v.Note != note || !v.Gate || v.SustainDeferred) continue;
            if (_sustain) v.SustainDeferred = true;
            else v.Release();
        }
    }

    void IVoiceSink.MonoStart(int note, int velocity, float glideMs, bool retrigger)
    {
        var v = _voices[0];
        long age = ++_age;
        v.DetuneOffsetCents = 0f; v.PanSpread = 0f;
        v.GlideMs = glideMs;
        if (v.Active && !v.Pending)
        {
            v.SlideTo(note);                       // GlideMs 0 = instant
            if (retrigger || !v.Gate) v.Retrigger(velocity, age);
        }
        else if (v.Active) { v.SlideTo(note); v.Retrigger(velocity, age); }
        else v.Start(_sample, note, velocity, age);
    }

    void IVoiceSink.MonoStop()
    {
        var v = _voices[0];
        if (v.Active && (v.Gate || v.SustainDeferred)) v.Release();
    }

    public void SetSustain(bool down)
    {
        _sustain = down;
        _ctl.SetSustain(down);
        if (down) return;
        foreach (var v in _voices)
            if (v.Active && v.SustainDeferred) v.Release();
    }

    public void SetPitchBend(float value) => _bendTarget = Math.Clamp(value, -1f, 1f);

    /// <summary>The mod wheel has no target on this layer yet (TODO with the LFO/MOD milestone).</summary>
    public void SetModWheel(float value) { }

    // ---------------------------------------------------------------- rendering

    private void UpdateParams()
    {
        int i = _index;
        _mod.Update();
        int wave = Math.Clamp((int)MathF.Round(_params.Get(i, ParamId.Wave)), 1, ParamTable.LineInWave);
        int slot = Math.Min(wave, NoiseBank.SlotCount);
        bool ln = wave == ParamTable.LineInWave;
        if (ln != _lineOn)
        {
            _lineOn = ln;
            if (ln)
            {
                _ctl.AllNotesOff();                 // the sample voices fade out with their release; the keyboard is dead from now on
                _lineLatch = _lineNotify = true; _lineInit = false;
                _lineVm.Retrigger();
                _lineFl.Reset(); _lineFr.Reset();
                _lineEnv.SetTimes(_attackMs, _releaseMs);
                _lineEnv.NoteOn();
            }
            else _lineEnv.NoteOff();
        }
        if (!ln && _bank.IsReady(slot))
        {
            var s = _bank.Get(slot);
            if (s != null && !ReferenceEquals(s, _sample))
            {
                _sample = s;
                foreach (var v in _voices) v.SwapSample(s);
            }
        }

        var mode = _params.Get(i, ParamId.NoisePlayMode) >= 0.5f ? SamplePlayMode.OneShot : SamplePlayMode.Loop;
        if (mode != _mode)
        {
            _mode = mode;
            foreach (var v in _voices) v.SetMode(mode);
        }

        _balance.SetTarget(_params.Get(i, ParamId.Harmonic));
        _cutoff.SetTarget(_params.Get(i, ParamId.Cutoff));
        _reso.SetTarget(_params.Get(i, ParamId.Resonance));
        _level.SetTarget(_params.Get(i, ParamId.Level));
        _pan.SetTarget(_params.Get(i, ParamId.Pan));
        _bend.SetTarget(_bendTarget);
        _filter = (FilterType)(int)_params.Get(i, ParamId.FilterType) switch
        {
            FilterType.LowPass => FilterMode.LowPass,
            FilterType.HighPass => FilterMode.HighPass,
            FilterType.BandPass => FilterMode.BandPass,
            _ => FilterMode.Off,
        };
        // Tuning: table per layer (temperament + TuningKey + master tune); SLFG/CHKR/PLNT ignore master tune and OCTAVE.
        _tuning.Update((Temperament)(int)_params.Get(GlobalParamId.Temperament), (int)_params.Get(i, ParamId.TuningKey),
            _params.Get(GlobalParamId.MasterTuneCents));
        _tuneAll.SetTarget(_params.Get(GlobalParamId.TuneAllCents));
        _octaveSemis = _tuning.IsSpecial ? 0f : 12f * _params.Get(i, ParamId.Octave);
        _octave.SetTarget(_octaveSemis);
        _bendRange = _params.Get(GlobalParamId.PitchBendRange);

        float a = _params.Get(i, ParamId.Attack), r = _params.Get(i, ParamId.Release);
        if (a != _attackKnob || r != _releaseKnob)
        {
            _attackKnob = a; _releaseKnob = r;
            float am = ParamCurves.AttackMs(a), rm = ParamCurves.ReleaseMs(r);
            _attackMs = am; _releaseMs = rm;
            _lineEnv.SetTimes(am, rm);
            foreach (var v in _voices) v.SetTimes(am, rm);
        }
    }

    public void Render(Span<float> interleavedStereo, int frames)
    {
        _ctl.Sync();
        UpdateParams();
        int offset = 0;
        while (offset < frames)
        {
            _ctl.ProcessArpEvents();
            int n = Math.Min(Math.Min(SubBlock, frames - offset), Math.Max(1, _ctl.SamplesToNextArpEvent()));
            RenderSub(interleavedStereo, offset, n);
            _ctl.AdvanceArp(n);
            offset += n;
        }
        int active = 0;
        foreach (var v in _voices) if (v.Active) active++;
        ActiveVoices = active;
    }

    private void RenderSub(Span<float> output, int offset, int n)
    {
        _balance.Skip(n); _cutoff.Skip(n); _reso.Skip(n); _level.Skip(n); _pan.Skip(n); _bend.Skip(n); _tuneAll.Skip(n); _octave.Skip(n);
        _mod.BeginSub(n);       // layer-level LFO clocks and send modulation

        // output gain ramped per sample (the LEVEL curve is dB-linear: a few knob units can be a 2 dB step)
        float gNew = ParamCurves.LevelGain(_level.Current) * VoiceMixScale;
        float g0 = _gPrev < 0f ? gNew : _gPrev;
        _gPrev = gNew;

        bool any = false;
        foreach (var v in _voices) if (v.Active) { any = true; break; }
        bool lineAct = _lineEnv.IsActive;
        if (!any && !lineAct) return;

        // HARMONIC = balance: 0 noise only, 63.5 equal power centre, 127 sample only
        float t = Math.Clamp(_balance.Current, 0f, 127f) * (1f / 127f) * (MathF.PI * 0.5f);
        var block = new NoiseBlock
        {
            PitchSemis = _octave.Current + _bend.Current * _bendRange + _tuneAll.Current * 0.01f,
            SrcRatio = _sample != null ? _sample.SampleRate / _fs : 1.0,
            NoiseGain = MathF.Cos(t),
            SampleGain = MathF.Sin(t),
            Filter = _filter,
            CutoffHz = ParamCurves.CutoffHz(_cutoff.Current),
            Q = ParamCurves.ResonanceQ(_reso.Current),
            BandwidthOct = ParamCurves.BandpassOctaves(_reso.Current),
            CutoffKnob = _cutoff.Current,
            ResoKnob = _reso.Current,
            Pan = _pan.Current,
            BalanceKnob = _balance.Current,
            Mod = _mod,
        };

        var mixL = _mixL.AsSpan(0, n);
        var mixR = _mixR.AsSpan(0, n);
        mixL.Clear(); mixR.Clear();
        foreach (var v in _voices)
            if (v.Active) v.Process(mixL, mixR, n, in block);
        if (lineAct) RenderLine(mixL, mixR, offset, n, in block);

        float gs = (gNew - g0) / n, g = g0;
        int o = offset * 2;      // the voices already applied the pan law
        for (int i = 0; i < n; i++)
        {
            g += gs;
            output[o++] += mixL[i] * g;
            output[o++] += mixR[i] * g;
        }
    }

    /// <summary>
    /// The LN.IN "voice": line input -> SVF (L / R) -> AR envelope (x LFO LEVEL) -> pan. Compensates the layer's VoiceMixScale so that the
    /// line passes at unity before LEVEL / PAN. Only CUTOFF / RESO / PAN / LEVEL LFO destinations are honoured (the others have no meaning here).
    /// </summary>
    private void RenderLine(Span<float> mixL, Span<float> mixR, int offset, int n, in NoiseBlock b)
    {
        var m = _mod; var vm = _lineVm;
        if (_lineNotify) { _lineNotify = false; m.NoteStarted(); }
        vm.Prepare(m, n, 0);
        if (_lineLatch) { _lineLatch = false; _lineFl.SetModeImmediate(b.Filter); _lineFr.SetModeImmediate(b.Filter); }
        else { _lineFl.Mode = b.Filter; _lineFr.Mode = b.Filter; }
        if (b.Filter != FilterMode.Off)
        {
            float ck = Math.Clamp(b.CutoffKnob + vm.Cutoff, 0f, 127f), rk = Math.Clamp(b.ResoKnob + vm.Reso, 0f, 127f);
            float cHz = ParamCurves.CutoffHz(ck);
            if (b.Filter == FilterMode.BandPass)
            {
                float bw = ParamCurves.BandpassOctaves(rk);
                _lineFl.SetBandwidthOctaves(cHz, bw); _lineFr.SetBandwidthOctaves(cHz, bw);
            }
            else
            {
                float q = ParamCurves.ResonanceQ(rk);
                _lineFl.SetParameters(cHz, q); _lineFr.SetParameters(cHz, q);
            }
        }
        var (tpl, tpr) = ParamCurves.PanGains(Math.Clamp(b.Pan + vm.Pan, -63f, 63f));
        if (!_lineInit) { _lnPl = tpl; _lnPr = tpr; _lineInit = true; }
        float pls = (tpl - _lnPl) / n, prs = (tpr - _lnPr) / n, pl = _lnPl, pr = _lnPr;
        bool hasLvl = vm.HasLvl;
        var line = _line;
        bool src = line != null && offset + n <= line.Count;
        const float comp = 1f / VoiceMixScale;
        for (int i = 0; i < n; i++)
        {
            float l = src ? line!.L[offset + i] : 0f, r = src ? line!.R[offset + i] : 0f;
            l = _lineFl.Process(l); r = _lineFr.Process(r);
            float e = _lineEnv.Next() * comp;
            if (hasLvl) e *= vm.Lvl[i];
            mixL[i] += l * e * pl;
            mixR[i] += r * e * pr;
            pl += pls; pr += prs;
        }
        _lnPl = tpl; _lnPr = tpr;
    }

    /// <summary>Test/diagnostic: voices currently allocated for <paramref name="note"/>.</summary>
    public int VoicesForNote(int note)
    {
        int c = 0;
        foreach (var v in _voices) if (v.Active && v.Note == note) c++;
        return c;
    }
}
