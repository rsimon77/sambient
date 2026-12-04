using Avalonia.Headless.XUnit;
using Sambient.App.Views;
using Sambient.Seq;
using Sambient.Seq.Import;
using Xunit;

namespace Sambient.App.Tests;

/// <summary>The shared import dialog with a native preset pack: rows, default target (first free user slots), overflow report.</summary>
[Collection("headless-ui")]
public class PackImportDialogTests
{
    private static AmbientFileResult PackFile(int count)
    {
        var pack = new PresetPack { Name = "Demo pack" };
        for (int i = 0; i < count; i++)
            pack.Presets.Add(new PackPreset { Palette = new PatternPalette("DEMO" + i), Category = "AMBIENT", Description = "demo preset " + i });
        return new AmbientFileResult { Source = "demo.sambientpack", Pack = pack };
    }

    [AvaloniaFact]
    public void Pack_rows_default_to_the_first_free_user_slots()
    {
        var project = Project.CreateNew();
        var dlg = new AmbientImportDialog(project, [PackFile(3)]);
        Assert.Equal("Import preset pack", dlg.Title);
        var plan = dlg.CurrentPlan!;
        Assert.Equal(3, plan.Assignments.Count);
        Assert.Equal((4, 0), (plan.Assignments[0].Bank, plan.Assignments[0].Slot));
        Assert.Equal(0, plan.OverwriteCount);
        Assert.Equal(0, plan.NotPlaced);
    }

    [AvaloniaFact]
    public void A_pack_larger_than_the_free_space_reports_what_does_not_fit()
    {
        var project = Project.CreateNew();
        var dlg = new AmbientImportDialog(project, [PackFile(70)]);   // 4 user banks x 16 = 64 free slots
        Assert.Equal(64, dlg.CurrentPlan!.Assignments.Count);
        Assert.Equal(6, dlg.CurrentPlan.NotPlaced);
    }
}
