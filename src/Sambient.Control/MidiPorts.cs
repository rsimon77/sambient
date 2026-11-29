using Melanchall.DryWetMidi.Common;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Multimedia;

namespace Sambient.Control;

/// <summary>An opened MIDI input. <see cref="Received"/> is raised on a driver thread.</summary>
public interface IMidiInputPort : IDisposable
{
    string Name { get; }
    event Action<MidiMessage>? Received;
}

public interface IMidiOutputPort : IDisposable
{
    string Name { get; }
    void Send(MidiMessage message);
}

/// <summary>Lists and opens MIDI ports. The real implementation is <see cref="DryWetMidiPortFactory"/> (CoreMIDI); tests use fakes.</summary>
public interface IMidiPortFactory
{
    IReadOnlyList<MidiPortInfo> List();
    IMidiInputPort? OpenInput(string name);
    IMidiOutputPort? OpenOutput(string name);
}

/// <summary>CoreMIDI ports through DryWetMIDI.</summary>
public sealed class DryWetMidiPortFactory : IMidiPortFactory
{
    public IReadOnlyList<MidiPortInfo> List() => MidiPortCatalog.ListAll();

    public IMidiInputPort? OpenInput(string name)
    {
        InputDevice? device = null;
        foreach (var d in InputDevice.GetAll()) { if (device == null && d.Name == name) device = d; else d.Dispose(); }
        return device == null ? null : new Input(device);
    }

    public IMidiOutputPort? OpenOutput(string name)
    {
        OutputDevice? device = null;
        foreach (var d in OutputDevice.GetAll()) { if (device == null && d.Name == name) device = d; else d.Dispose(); }
        return device == null ? null : new Output(device);
    }

    private sealed class Input : IMidiInputPort
    {
        private readonly InputDevice _d;
        public string Name => _d.Name;
        public event Action<MidiMessage>? Received;

        public Input(InputDevice d)
        {
            _d = d;
            d.EventReceived += (_, e) => { if (TryConvert(e.Event, out var m)) Received?.Invoke(m); };
            d.StartEventsListening();
        }

        public void Dispose()
        {
            try { _d.StopEventsListening(); } catch { }
            _d.Dispose();
        }
    }

    private sealed class Output : IMidiOutputPort
    {
        private readonly OutputDevice _d;
        public string Name => _d.Name;
        public Output(OutputDevice d) => _d = d;

        public void Send(MidiMessage m)
        {
            if (ToEvent(m) is { } ev) { try { _d.SendEvent(ev); } catch { /* unplugged: the next rescan drops the port */ } }
        }

        public void Dispose() => _d.Dispose();
    }

    internal static bool TryConvert(MidiEvent e, out MidiMessage m)
    {
        switch (e)
        {
            case NoteOnEvent on: m = MidiMessage.NoteOn(on.Channel, on.NoteNumber, on.Velocity); return true;
            case NoteOffEvent off: m = MidiMessage.NoteOff(off.Channel, off.NoteNumber); return true;
            case ControlChangeEvent cc: m = MidiMessage.Cc(cc.Channel, cc.ControlNumber, cc.ControlValue); return true;
            case ProgramChangeEvent pc: m = MidiMessage.Program(pc.Channel, pc.ProgramNumber); return true;
            case PitchBendEvent pb: m = MidiMessage.PitchBend(pb.Channel, pb.PitchValue); return true;
            case ChannelAftertouchEvent at: m = MidiMessage.ChannelPressure(at.Channel, at.AftertouchValue); return true;
            case TimingClockEvent: m = MidiMessage.Realtime(MidiMessage.Clock); return true;
            case StartEvent: m = MidiMessage.Realtime(MidiMessage.Start); return true;
            case ContinueEvent: m = MidiMessage.Realtime(MidiMessage.Continue); return true;
            case StopEvent: m = MidiMessage.Realtime(MidiMessage.Stop); return true;
            case ActiveSensingEvent: m = MidiMessage.Realtime(MidiMessage.ActiveSensing); return true;
            case SongPositionPointerEvent sp: m = MidiMessage.SongPositionPointer(sp.PointerValue); return true;
            default: m = default; return false;
        }
    }

    internal static MidiEvent? ToEvent(MidiMessage m)
    {
        var ch = (FourBitNumber)m.Channel;
        switch (m.Kind)
        {
            case MidiMessage.NoteOnStatus: return new NoteOnEvent((SevenBitNumber)m.Data1, (SevenBitNumber)m.Data2) { Channel = ch };
            case MidiMessage.NoteOffStatus: return new NoteOffEvent((SevenBitNumber)m.Data1, (SevenBitNumber)m.Data2) { Channel = ch };
            case MidiMessage.ControlChangeStatus: return new ControlChangeEvent((SevenBitNumber)m.Data1, (SevenBitNumber)m.Data2) { Channel = ch };
            case MidiMessage.ProgramChangeStatus: return new ProgramChangeEvent((SevenBitNumber)m.Data1) { Channel = ch };
            case MidiMessage.PitchBendStatus: return new PitchBendEvent((ushort)m.Value14) { Channel = ch };
            case MidiMessage.ChannelPressureStatus: return new ChannelAftertouchEvent((SevenBitNumber)m.Data1) { Channel = ch };
            case MidiMessage.Clock: return new TimingClockEvent();
            case MidiMessage.Start: return new StartEvent();
            case MidiMessage.Continue: return new ContinueEvent();
            case MidiMessage.Stop: return new StopEvent();
            case MidiMessage.ActiveSensing: return new ActiveSensingEvent();
            case MidiMessage.SongPosition: return new SongPositionPointerEvent((ushort)m.Value14);
            default: return null;
        }
    }
}
