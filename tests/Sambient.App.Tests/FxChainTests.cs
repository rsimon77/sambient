using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Sambient.App.Controls;
using Sambient.App.FxChain;
using Sambient.App.Tips;
using Sambient.App.ViewModels;
using Sambient.App.Views;
using Sambient.Engine;
using Xunit;

namespace Sambient.App.Tests;

/// <summary>The FX chain strip: flow order for PRE / POST, block geometry and hit-testing, the 30 Hz snapshot and the click actions.</summary>
[Collection("headless-ui")]
public class FxChainTests
{
    [Fact]
    public void Order_PostPutsThePatternLevelBeforeTheFx_PreTheOtherWayRound()
    {
        Assert.Equal([FxBlock.Layers, FxBlock.Sends, FxBlock.Grain, FxBlock.Reverb, FxBlock.PatternLevel, FxBlock.MasterFx, FxBlock.Volume, FxBlock.Out],
            FxChainLayout.Order(pre: false, lineActive: false));
        Assert.Equal([FxBlock.Layers, FxBlock.Sends, FxBlock.Grain, FxBlock.Reverb, FxBlock.MasterFx, FxBlock.PatternLevel, FxBlock.Volume, FxBlock.Out],
            FxChainLayout.Order(pre: true, lineActive: false));
        Assert.Equal(FxBlock.Line, FxChainLayout.Order(false, true)[0]);                   // the running line input is an extra source in front
        Assert.Equal(9, FxChainLayout.Order(true, true).Count);
    }

    [Theory]
    [InlineData(1240, false), InlineData(1240, true), InlineData(700, true), InlineData(300, false)]
    public void Blocks_AreOrderedLeftToRight_WithGaps_AndStayInsideTheStrip(double width, bool line)
    {
        foreach (bool pre in new[] { false, true })
        {
            var blocks = FxChainLayout.Compute(width, 42, pre, line);
            Assert.Equal(FxChainLayout.Order(pre, line), blocks.Select(b => b.Block));
            for (int i = 0; i < blocks.Count; i++)
            {
                Assert.True(blocks[i].Rect.Width >= FxChainLayout.MinBlockW - 0.5);
                Assert.True(blocks[i].Rect.Y >= FxChainLayout.TopLane && blocks[i].Rect.Bottom <= 42);
                if (i > 0) Assert.True(blocks[i].Rect.X >= blocks[i - 1].Rect.Right + FxChainLayout.Gap - 1, $"gap before block {i}");
            }
            if (width >= 700) Assert.True(blocks[^1].Rect.Right <= width + 1);
        }
    }

    [Fact]
    public void HitTest_FindsTheBlockUnderThePoint_AndNothingInTheGapsOrTheTopLane()
    {
        var blocks = FxChainLayout.Compute(1240, 42, pre: false, lineActive: false);
        foreach (var (b, r) in blocks) Assert.Equal(b, FxChainLayout.HitTest(blocks, r.Center));
        var reverb = blocks.First(b => b.Block == FxBlock.Reverb).Rect;
        Assert.Null(FxChainLayout.HitTest(blocks, new Point(reverb.Right + FxChainLayout.Gap / 2, reverb.Center.Y)));
        Assert.Null(FxChainLayout.HitTest(blocks, new Point(reverb.Center.X, 2)));
        Assert.Equal(FxBlock.Reverb, FxChainLayout.HitTest(blocks, new Point(reverb.X + 0.5, reverb.Y + 0.5)));
    }

    [Fact]
    public void LoudestLayer_FollowsTheMeters_AndFallsBackToTheSelection()
    {
        var s = new FxChainState { LayerLevels = [0.1f, 0.05f, 0.4f, 0.4f], SelectedLayer = 1 };
        Assert.Equal(2, FxChainLayout.LoudestLayer(s));
        Assert.Equal(1, FxChainLayout.LoudestLayer(new FxChainState { LayerLevels = [0, 0, 0, 0], SelectedLayer = 1 }));
    }

    [Fact]
    public void BarFraction_MapsMinus60ToZeroDbToTheFullBar()
    {
        Assert.Equal(0, FxChainLayout.BarFraction(0f));
        Assert.Equal(0, FxChainLayout.BarFraction(0.0005f));
        Assert.Equal(1, FxChainLayout.BarFraction(1f), 6);
        Assert.Equal(0.5, FxChainLayout.BarFraction(0.0316228f), 3);                       // -30 dBFS
        Assert.Equal(1, FxChainLayout.BarFraction(2f));
    }

    [Fact]
    public void EveryChainTopicExists()
    {
        foreach (var id in new[] { "chain.view", "chain.line", "chain.layers", "chain.sends", "chain.reverb", "chain.fx", "chain.ptn", "chain.vol", "chain.out" })
            Assert.True(HelpTexts.Contains(id), id);
    }

    private sealed class Rig : IDisposable
    {
        private readonly string _sandbox = Path.Combine(Path.GetTempPath(), "sambient-chain-" + Guid.NewGuid().ToString("N"));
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
            Vm.UiScale = 100;
            Window = new MainWindow { DataContext = Vm, Width = 1280, Height = 800 };
            Window.Show();
            Layout();
        }

        public void Layout()
        {
            for (int i = 0; i < 4; i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Window.UpdateLayout(); }
        }

        public void Dispose()
        {
            Window.Close();
            Vm.Dispose();
            foreach (var (k, v) in _old) Environment.SetEnvironmentVariable(k, v);
            try { Directory.Delete(_sandbox, true); } catch { /* best effort */ }
        }
    }

    [AvaloniaFact]
    public void TheStrip_ShowsInTheFxRow_IsCompact_AndFollowsTheRoutingSwitch()
    {
        using var rig = new Rig();
        var strip = rig.Window.GetVisualDescendants().OfType<FxChainView>().Single();
        Assert.InRange(strip.Bounds.Height, 30, 56);
        Assert.True(strip.Bounds.Width > 800);
        Assert.Equal("chain.view", Help.TopicOf(strip));

        rig.Vm.FxPre = false; rig.Vm.Tick(); rig.Layout();
        Assert.False(rig.Vm.FxChain.Pre);
        Assert.Equal(FxBlock.PatternLevel, strip.Blocks[4].Block);
        rig.Vm.FxPre = true; rig.Vm.Tick(); rig.Layout();
        Assert.True(rig.Vm.FxChain.Pre);
        Assert.Equal(FxBlock.MasterFx, strip.Blocks[4].Block);
        Assert.Equal(FxBlock.PatternLevel, strip.Blocks[5].Block);
    }

    [AvaloniaFact]
    public void TheSnapshot_ShowsTheEffectSettingsAndTheOffState()
    {
        using var rig = new Rig();
        rig.Vm.SelectedFx = rig.Vm.FxTypes[0];
        rig.Vm.SelectedReverb = rig.Vm.ReverbTypes[0];
        rig.Vm.Tick();
        Assert.True(rig.Vm.FxChain.FxOff);
        Assert.True(rig.Vm.FxChain.ReverbOff);
        Assert.Equal("OFF", rig.Vm.FxChain.FxText);
        rig.Vm.SelectedFx = rig.Vm.FxTypes[1];
        rig.Vm.SelectedReverb = rig.Vm.ReverbTypes[3];
        rig.Vm.Tick();
        Assert.False(rig.Vm.FxChain.FxOff);
        Assert.StartsWith(rig.Vm.FxTypes[1].Text, rig.Vm.FxChain.FxText);
        Assert.StartsWith(rig.Vm.ReverbTypes[3].Text, rig.Vm.FxChain.ReverbText);
        Assert.False(rig.Vm.FxChain.LineActive);                                          // no input stream running in the tests
    }

    [AvaloniaFact]
    public void Clicks_SelectTheLoudestLayer_OpenSampling_AndAskForTheMatchingSectionFlash()
    {
        using var rig = new Rig();
        rig.Vm.FxChain = new FxChainState { LayerLevels = [0.02f, 0.05f, 0.5f, 0.1f], SelectedLayer = 0 };
        Assert.Equal(FxChainFocus.None, rig.Vm.ClickFxBlock(FxBlock.Layers));
        Assert.Equal(2, rig.Vm.SelectedLayerIndex);
        Assert.Equal(FxChainFocus.Reverb, rig.Vm.ClickFxBlock(FxBlock.Reverb));
        Assert.Equal(FxChainFocus.Reverb, rig.Vm.ClickFxBlock(FxBlock.Sends));
        Assert.Equal(FxChainFocus.MasterFx, rig.Vm.ClickFxBlock(FxBlock.MasterFx));
        Assert.Equal(FxChainFocus.Pattern, rig.Vm.ClickFxBlock(FxBlock.PatternLevel));
        Assert.Equal(FxChainFocus.None, rig.Vm.ClickFxBlock(FxBlock.Volume));
        rig.Vm.ClickFxBlock(FxBlock.Line);
        Assert.Equal(Array.IndexOf(MainViewModel.DrawerKeys, "sampling"), rig.Vm.SelectedDrawer);
    }
}

/// <summary>Picking a row of the preset list (the list is rebuilt by the pick) must not crash the selection model.</summary>
[Collection("headless-ui")]
public class PresetPickerUiTests
{
    [AvaloniaFact]
    public void PickingAPresetFromTheOpenList_AppliesIt_WithoutCrashing()
    {
        string sandbox = Path.Combine(Path.GetTempPath(), "sambient-pick-" + Guid.NewGuid().ToString("N"));
        var old = new Dictionary<string, string?>();
        foreach (var (k, v) in new[] { ("SAMBIENT_DATA_DIR", Path.Combine(sandbox, "data")), ("SAMBIENT_PROJECTS_DIR", Path.Combine(sandbox, "Documents", "Sambient")) })
        { old[k] = Environment.GetEnvironmentVariable(k); Environment.SetEnvironmentVariable(k, v); }
        var vm = new MainViewModel();
        vm.MasterKnob.Value = 0;
        var w = new MainWindow { DataContext = vm, Width = 1280, Height = 800 };
        try
        {
            w.Show();
            void Pump() { for (int i = 0; i < 4; i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); w.UpdateLayout(); } }
            Pump();
            var btn = w.GetVisualDescendants().OfType<Avalonia.Controls.Button>().Single(b => b.Name == "PresetButton");
            var fly = (Avalonia.Controls.Flyout)btn.Flyout!;
            fly.ShowAt(btn);
            Pump();
            var list = ((Avalonia.Controls.StackPanel)fly.Content!).Children.OfType<Avalonia.Controls.ListBox>().Single();
            for (int pick = 0; pick < 2; pick++)
            {
                if (!fly.IsOpen) { fly.ShowAt(btn); Pump(); }
                int idx = vm.PresetRows.ToList().FindIndex(r => r.IsPreset && !r.IsCurrent);
                var expected = vm.PresetRows[idx].Preset!;
                list.SelectedIndex = idx;
                Pump();
                Assert.Same(expected, vm.CurrentPreset);
                Assert.Null(list.SelectedItem);
                Assert.False(fly.IsOpen);
            }
        }
        finally
        {
            w.Close(); vm.Dispose();
            foreach (var (k, v) in old) Environment.SetEnvironmentVariable(k, v);
            try { Directory.Delete(sandbox, true); } catch { }
        }
    }
}
