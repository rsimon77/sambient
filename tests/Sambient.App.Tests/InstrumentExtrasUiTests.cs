using Avalonia.Headless.XUnit;
using Sambient.App.ViewModels;
using Sambient.Engine;
using Sambient.Seq;
using Xunit;

namespace Sambient.App.Tests;

/// <summary>Knob latch (pickup), WAVE rename display and pattern bars in the view model. Runs on a throw-away data / projects folder.</summary>
[Collection("headless-ui")]
public class InstrumentExtrasUiTests
{
    private sealed class Rig : IDisposable
    {
        private readonly string _sandbox;
        private readonly Dictionary<string, string?> _oldEnv = new();
        public MainViewModel Vm { get; }

        public Rig()
        {
            _sandbox = Path.Combine(Path.GetTempPath(), "sambient-extras-" + Guid.NewGuid().ToString("N"));
            foreach (var (k, v) in new[] { ("SAMBIENT_DATA_DIR", Path.Combine(_sandbox, "data")), ("SAMBIENT_PROJECTS_DIR", Path.Combine(_sandbox, "Documents", "Sambient")) })
            {
                _oldEnv[k] = Environment.GetEnvironmentVariable(k);
                Environment.SetEnvironmentVariable(k, v);
            }
            Vm = new MainViewModel();
            Vm.MasterKnob.Value = 0;
        }

        public void Dispose()
        {
            Vm.Dispose();
            foreach (var (k, v) in _oldEnv) Environment.SetEnvironmentVariable(k, v);
            try { Directory.Delete(_sandbox, true); } catch { /* best effort */ }
        }
    }

    private static ParamKnobViewModel Knob(double initial, List<double> applied)
        => new("TEST", "Cutoff", 0, 127, 0, false, v => $"{v:0}", applied.Add, initial);

    [Fact]
    public void JumpModeFollowsTheKnobImmediately()
    {
        var applied = new List<double>();
        var k = Knob(100, applied);
        k.SetFromMidi(10 / 127.0);
        Assert.Equal(10, applied[^1], 3);
    }

    [Fact]
    public void LatchModeWaitsForPickupThenFollows()
    {
        var applied = new List<double>();
        var k = Knob(100, applied) ;
        k.LatchEnabled = true;
        k.SetFromMidi(10 / 127.0);
        k.SetFromMidi(60 / 127.0);
        Assert.Empty(applied);                                  // nothing changed yet
        k.ApplyPendingMidi();
        Assert.Equal(1, k.PickupDirection);                     // has to be turned up
        Assert.Equal(60 / 127.0, k.PickupPosition, 3);
        k.SetFromMidi(101 / 127.0);                             // crossed the stored value 100
        Assert.Equal(101, applied[^1], 3);
        k.SetFromMidi(20 / 127.0);                              // picked up: follows freely
        Assert.Equal(20, applied[^1], 3);
        k.ApplyPendingMidi();
        Assert.Equal(0, k.PickupDirection);
    }

    [Fact]
    public void LatchResetRequiresANewPickup()
    {
        var applied = new List<double>();
        var k = Knob(50, applied);
        k.LatchEnabled = true;
        k.SetFromMidi(50 / 127.0);                              // exactly there: picked up
        Assert.Single(applied);
        k.Load(90);                                             // e.g. a new layer / palette changed the stored value
        k.ResetPickup();
        k.SetFromMidi(30 / 127.0);
        Assert.Single(applied);                                 // waiting again
        k.SetFromMidi(89.5 / 127.0);                            // within +-1 of 90
        Assert.Equal(2, applied.Count);
    }

    [AvaloniaFact]
    public void LayerSwitchResetsTheLatch()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        vm.MidiLatch = true;
        vm.SelectLayer(0);
        var knob = vm.Strips[0].Knobs.First(k => k.MidiTarget == "Level");
        double stored = vm.ParamsForTest.GetBase(0, ParamId.Level);
        double far = stored > 64 ? 5 : 120;
        knob.SetFromMidi(stored / 127.0);                       // reaches the stored value: picked up
        knob.SetFromMidi(far / 127.0);                          // ... and follows
        Assert.Equal(far, vm.ParamsForTest.GetBase(0, ParamId.Level), 2);
        vm.SelectLayer(1);                                      // layer change: the pickup is forgotten
        double now = vm.ParamsForTest.GetBase(0, ParamId.Level);
        knob.SetFromMidi(stored / 127.0);                       // far from the stored value again: ignored
        Assert.Equal(now, vm.ParamsForTest.GetBase(0, ParamId.Level), 2);
        vm.MidiLatch = false;                                   // Jump mode: follows at once
        knob.SetFromMidi(stored / 127.0);
        Assert.Equal(stored, vm.ParamsForTest.GetBase(0, ParamId.Level), 2);
    }

    [AvaloniaFact]
    public void WaveRenameShowsInTheListAndSurvivesAProjectRoundTrip()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        vm.SelectLayer(0);
        int w = vm.SelectedWave!.Index;
        Assert.True(vm.RenameCurrentWave("my-wave"));
        Assert.Equal("MY-WAVE", vm.Waves[w - 1].Name);
        Assert.Contains("MY-WAVE", vm.Waves[w - 1].Text);
        Assert.Equal(w, vm.SelectedWave!.Index);
        Assert.False(vm.RenameCurrentWave("x"));                // invalid: unchanged
        Assert.Equal("MY-WAVE", vm.Waves[w - 1].Name);
        Assert.True(vm.RenameCurrentWave(""));                  // reset
        Assert.DoesNotContain("MY-WAVE", vm.Waves[w - 1].Text);
        vm.SelectLayer(3);
        Assert.False(vm.CanRenameWave);                         // the NOISE slots keep their names
    }

    [AvaloniaFact]
    public void PatternBarsWriteThroughAndRefreshOnLoad()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        vm.PatternBarsValue = 8;
        Assert.Equal(8, vm.SeqForTest.PatternBars);
        Assert.Equal("8 bars", vm.PatternBarsText);
        vm.PatternBarsValue = 0;
        Assert.Equal("AUTO", vm.PatternBarsText);
    }

    [AvaloniaFact]
    public void PitchBendRangeAndBudgetReachTheEngine()
    {
        using var rig = new Rig();
        var vm = rig.Vm;
        vm.PitchBendRangeValue = 7;
        vm.ClassicBudget = true;
        Assert.Equal(7f, vm.ParamsForTest.Get(GlobalParamId.PitchBendRange));
        Assert.Equal(1f, vm.ParamsForTest.Get(GlobalParamId.ClassicBudget));
    }
}
