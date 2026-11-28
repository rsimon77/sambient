using Sambient.App.Settings;
using Sambient.Control;
using Xunit;

namespace Sambient.App.Tests;

public class MidiSettingsTests
{
    private static string Temp() => Path.Combine(Path.GetTempPath(), "sambient-midiset-" + Guid.NewGuid().ToString("N") + ".json");

    [Fact]
    public void Legacy_MidiChannelToLayer_True_IsMigratedToLayerChannels()
    {
        var path = Temp();
        try
        {
            File.WriteAllText(path, "{ \"MidiChannelToLayer\": true }");
            var s = AppSettings.Load(path);
            Assert.Equal([1, 2, 3, 4], s.Midi!.LayerChannels);
            Assert.Equal(MidiChannels.Any, s.Midi.AutoChannel);
            Assert.True(s.Midi.ChannelToLayer);
            Assert.False(s.MidiChannelToLayer);                   // legacy flag consumed
            // old behaviour: channels 1..4 -> layers 1..4, the rest -> selected layer
            Assert.Equal(1 << 2, s.Midi.LayerMask(2, selectedLayer: 0));
            Assert.Equal(1 << 1, s.Midi.LayerMask(9, selectedLayer: 1));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Legacy_MidiChannelToLayer_False_MeansDefaults()
    {
        var path = Temp();
        try
        {
            File.WriteAllText(path, "{ \"MidiChannelToLayer\": false, \"KeyboardOctave\": 2 }");
            var s = AppSettings.Load(path);
            Assert.Equal([0, 0, 0, 0], s.Midi!.LayerChannels);
            Assert.Equal(MidiChannels.Any, s.Midi.AutoChannel);
            Assert.False(s.Midi.ChannelToLayer);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Defaults_AreSensible()
    {
        var m = new MidiSettings();
        Assert.Null(m.InputPorts);                                // = Launchkey if present
        Assert.Empty(m.OutputPorts);
        Assert.Equal(MidiClockSource.Internal, m.ClockSource);
        Assert.False(m.TxClock);
        Assert.False(m.RxProgramChange);
        Assert.False(m.TxProgramChange);
        Assert.False(m.TxCc);
        Assert.False(m.Thru);
        Assert.False(m.TxActiveSensing);
        Assert.False(m.RxActiveSensing);
    }

    [Fact]
    public void Roundtrip_PersistsEverything()
    {
        var path = Temp();
        try
        {
            var s = AppSettings.Load(path);
            var m = s.Midi!;
            m.InputPorts = ["A", "B"];
            m.OutputPorts = ["C"];
            m.LayerChannels = [3, 0, 5, 16];
            m.OutChannels = [0, 2, 0, 9];
            m.AutoChannel = 7;
            m.PatternChannel = 10;
            m.ProgramChannel = 4;
            m.RxProgramChange = m.TxProgramChange = m.TxCc = m.Thru = m.TxActiveSensing = m.RxActiveSensing = m.TxClock = true;
            m.ClockSource = MidiClockSource.Midi;
            m.ClockInputPort = "B";
            s.Save();

            var t = AppSettings.Load(path).Midi!;
            Assert.Equal(["A", "B"], t.InputPorts);
            Assert.Equal(["C"], t.OutputPorts);
            Assert.Equal([3, 0, 5, 16], t.LayerChannels);
            Assert.Equal([0, 2, 0, 9], t.OutChannels);
            Assert.Equal(7, t.AutoChannel);
            Assert.Equal(10, t.PatternChannel);
            Assert.Equal(4, t.ProgramChannel);
            Assert.True(t.RxProgramChange && t.TxProgramChange && t.TxCc && t.Thru && t.TxActiveSensing && t.RxActiveSensing && t.TxClock);
            Assert.Equal(MidiClockSource.Midi, t.ClockSource);
            Assert.Equal("B", t.ClockInputPort);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Garbage_IsClamped()
    {
        var path = Temp();
        try
        {
            File.WriteAllText(path, "{ \"Midi\": { \"LayerChannels\": [99, -3], \"AutoChannel\": 40, \"ProgramChannel\": 77, \"OutChannels\": null, \"OutputPorts\": null } }");
            var m = AppSettings.Load(path).Midi!;
            Assert.Equal([16, 0, 0, 0], m.LayerChannels);
            Assert.Equal(MidiChannels.Any, m.AutoChannel);
            Assert.Equal(16, m.ProgramChannel);
            Assert.Equal([0, 0, 0, 0], m.OutChannels);
            Assert.NotNull(m.OutputPorts);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void ExistingMidiBlock_WinsOverTheLegacyFlag()
    {
        var path = Temp();
        try
        {
            File.WriteAllText(path, "{ \"MidiChannelToLayer\": true, \"Midi\": { \"AutoChannel\": 2 } }");
            var m = AppSettings.Load(path).Midi!;
            Assert.Equal([0, 0, 0, 0], m.LayerChannels);
            Assert.Equal(2, m.AutoChannel);
        }
        finally { File.Delete(path); }
    }
}
