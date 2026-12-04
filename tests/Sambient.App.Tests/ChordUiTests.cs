using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Sambient.App.Controls;
using Sambient.App.Tips;
using Sambient.App.ViewModels;
using Sambient.App.Views;
using Sambient.Engine;
using Xunit;

namespace Sambient.App.Tests;

/// <summary>The CHORD section of the VOICE area and the global SCALE choices: they bind to the engine, follow the layer, and carry tooltips.</summary>
[Collection("headless-ui")]
public class ChordUiTests
{
    private sealed class Rig : IDisposable
    {
        private readonly string _sandbox = Path.Combine(Path.GetTempPath(), "sambient-chord-" + Guid.NewGuid().ToString("N"));
        private readonly Dictionary<string, string?> _old = new();
        public readonly MainViewModel Vm;
        public readonly MainWindow Window;

        public Rig()
        {
            foreach (var (k, v) in new[] { ("SAMBIENT_DATA_DIR", Path.Combine(_sandbox, "data")), ("SAMBIENT_PROJECTS_DIR", Path.Combine(_sandbox, "Documents", "Sambient")) })
            {
                _old[k] = Environment.GetEnvironmentVariable(k);
                Environment.SetEnvironmentVariable(k, v);
            }
            Vm = new MainViewModel();
            Vm.MasterKnob.Value = 0;
            Vm.UiScale = 100; Vm.DrawerOpen = true; Vm.SelectDrawer(0);
            Window = new MainWindow { DataContext = Vm, Width = 1280, Height = 800 };
            Window.Show();
            Layout();
        }

        public void Layout()
        {
            for (int i = 0; i < 4; i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Window.UpdateLayout(); }
        }

        public StackPanel Row => Window.GetVisualDescendants().OfType<StackPanel>().Single(p => p.Name == "ChordRow");

        public void Dispose()
        {
            Window.Close();
            Vm.Dispose();
            foreach (var (k, v) in _old) Environment.SetEnvironmentVariable(k, v);
            try { Directory.Delete(_sandbox, true); } catch { /* best effort */ }
        }
    }

    [AvaloniaFact]
    public void ChordRow_IsInTheVoiceAreaOnSynthLayersOnly_AndEveryStepperHasATooltipTopic()
    {
        using var rig = new Rig();
        var steppers = rig.Row.GetVisualDescendants().OfType<ChoiceStepper>().ToList();
        Assert.Equal(3, steppers.Count);
        Assert.True(rig.Row.IsEffectivelyVisible);
        Assert.True(rig.Row.Bounds.Width > 150 && rig.Row.Bounds.Height > 10);
        Assert.Equal(17, rig.Vm.ChordStyleChoice.Options.Count);
        Assert.Equal(3, rig.Vm.ChordVoicingChoice.Options.Count);
        Assert.Equal(4, rig.Vm.ChordInversionChoice.Options.Count);
        foreach (var st in steppers)
        {
            string? id = st.Topic;
            Assert.False(string.IsNullOrEmpty(id));
            Assert.True(HelpTexts.Contains(id!), id);
        }
        foreach (var o in rig.Vm.ChordStyleChoice.Options.Concat(rig.Vm.ChordVoicingChoice.Options).Concat(rig.Vm.ScaleTypeChoice.Options))
            Assert.True(HelpTexts.Contains(o.HelpId!), o.HelpId);

        rig.Vm.SelectLayer(ParameterStore.NoiseLayerIndex);
        rig.Layout();
        Assert.False(rig.Row.IsEffectivelyVisible);
        rig.Vm.SelectLayer(0);
        rig.Layout();
        Assert.True(rig.Row.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public void Steppers_WriteTheSelectedLayersParameters_AndFollowTheLayerSwitch()
    {
        using var rig = new Rig();
        var p = rig.Vm.ParamsForTest;
        rig.Vm.ChordStyleChoice.Selected = rig.Vm.ChordStyleChoice.Options[9];
        rig.Vm.ChordVoicingChoice.Selected = rig.Vm.ChordVoicingChoice.Options[2];
        rig.Vm.ChordInversionChoice.Selected = rig.Vm.ChordInversionChoice.Options[3];
        Assert.Equal((9f, 2f, 3f), (p.GetBase(0, ParamId.ChordStyle), p.GetBase(0, ParamId.ChordVoicing), p.GetBase(0, ParamId.ChordInversion)));
        Assert.Equal(0f, p.GetBase(1, ParamId.ChordStyle));

        rig.Vm.SelectLayer(1);
        Assert.Equal(0, rig.Vm.ChordStyleChoice.Selected!.Value);
        rig.Vm.ChordStyleChoice.Selected = rig.Vm.ChordStyleChoice.Options[2];
        Assert.Equal(2f, p.GetBase(1, ParamId.ChordStyle));
        rig.Vm.SelectLayer(0);
        Assert.Equal((9, 2, 3), (rig.Vm.ChordStyleChoice.Selected!.Value, rig.Vm.ChordVoicingChoice.Selected!.Value, rig.Vm.ChordInversionChoice.Selected!.Value));
    }

    [AvaloniaFact]
    public void ScaleChoices_WriteTheGlobalScale_AndAreDisabledUnderAPureMajorMinorTemperament()
    {
        using var rig = new Rig();
        rig.Vm.ScaleRootChoice.Selected = rig.Vm.ScaleRootChoice.Options[7];
        rig.Vm.ScaleTypeChoice.Selected = rig.Vm.ScaleTypeChoice.Options[4];
        Assert.Equal(7f, rig.Vm.ParamsForTest.Get(GlobalParamId.ScaleRoot));
        Assert.Equal((float)ScaleType.Mixolydian, rig.Vm.ParamsForTest.Get(GlobalParamId.ScaleType));
        Assert.True(rig.Vm.ScaleEditable);
        rig.Vm.TemperamentChoice.Selected = rig.Vm.TemperamentChoice.Options[(int)Temperament.PureMinor];
        Assert.False(rig.Vm.ScaleEditable);
        rig.Vm.TemperamentChoice.Selected = rig.Vm.TemperamentChoice.Options[(int)Temperament.Equal];
        Assert.True(rig.Vm.ScaleEditable);
    }
}
