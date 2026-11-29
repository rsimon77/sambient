using Sambient.App.Projects;
using Sambient.App.ViewModels;
using Sambient.Seq;
using Sambient.Seq.Import;
using Xunit;

namespace Sambient.App.Tests;

/// <summary>The File / Import Sonicware Ambient preset flow of the view model with a fake dialog layer (throw-away data folders, no audio, no transport).</summary>
[Collection("headless-ui")]
public class AmbientImportFlowTests
{
    private sealed class FakeDialogs : IProjectDialogs
    {
        public ImportTargetMode Mode = ImportTargetMode.NextFree; public int Bank = 4, Slot = 0;
        public bool ConfirmAnswer = true;
        public int Confirms; public string? Message; public int FilesSeen;
        public Task<UnsavedChoice> AskUnsavedAsync(string projectName, string action) => Task.FromResult(UnsavedChoice.DontSave);
        public Task<string?> PickOpenPathAsync(string d) => Task.FromResult<string?>(null);
        public Task<string?> PickSavePathAsync(string d, string n) => Task.FromResult<string?>(null);
        public Task<IReadOnlyList<string>?> PickImportPathsAsync(string d) => Task.FromResult<IReadOnlyList<string>?>(null);
        public Task<ImportPlan?> ChooseAmbientImportAsync(Project project, IReadOnlyList<AmbientFileResult> files)
        {
            FilesSeen = files.Count;
            var items = files.Where(f => f.Parsed != null).Select(f => AmbientConverter.ToPalette(f.Parsed!.Pattern)).ToList();
            return Task.FromResult<ImportPlan?>(AmbientImportPlanner.Plan(project, items, Mode, Bank, Slot));
        }
        public Task<bool> AskRestoreAsync(AutosaveInfo info) => Task.FromResult(false);
        public Task<bool> ConfirmAsync(string title, string message, string okText) { Confirms++; return Task.FromResult(ConfirmAnswer); }
        public Task ShowMessageAsync(string title, string message) { Message = message; return Task.CompletedTask; }
    }

    private static async Task WithVm(Func<MainViewModel, FakeDialogs, string, Task> body)
    {
        string sandbox = Path.Combine(Path.GetTempPath(), "sambient-ambimp-" + Guid.NewGuid().ToString("N"));
        var old = new[] { "SAMBIENT_DATA_DIR", "SAMBIENT_PROJECTS_DIR" }.ToDictionary(k => k, Environment.GetEnvironmentVariable);
        Environment.SetEnvironmentVariable("SAMBIENT_DATA_DIR", Path.Combine(sandbox, "data"));
        Environment.SetEnvironmentVariable("SAMBIENT_PROJECTS_DIR", Path.Combine(sandbox, "Documents"));
        Directory.CreateDirectory(sandbox);
        try
        {
            using var vm = new MainViewModel();
            vm.MasterKnob.Value = 0;
            var dlg = new FakeDialogs(); vm.Dialogs = dlg;
            await body(vm, dlg, sandbox);
        }
        finally
        {
            foreach (var (k, v) in old) Environment.SetEnvironmentVariable(k, v);
            try { Directory.Delete(sandbox, true); } catch { /* best effort */ }
        }
    }

    private static string Write(string dir, string name, string pattern)
    {
        var p = new AmbientPattern { Name = pattern };
        p.StepData[0][0].SetNote(0, 60, 100);
        var path = Path.Combine(dir, name);
        File.WriteAllBytes(path, AmbientSyx.Encode(p));
        return path;
    }

    [Fact]
    public async Task Import_writes_into_free_user_slots_marks_dirty_and_reports()
        => await WithVm(async (vm, dlg, dir) =>
        {
            var a = Write(dir, "a.syx", "ONE."); var b = Write(dir, "b.syx", "TWO.");
            Assert.False(vm.Session.Project.IsDirty);
            await vm.ImportAmbientPathsAsync([a, b]);
            Assert.True(vm.Session.Project.IsDirty);
            Assert.Equal("ONE.", vm.Session.Project.GetName(4, 0).TrimEnd());
            Assert.Equal("TWO.", vm.Session.Project.GetName(4, 1).TrimEnd());
            Assert.Equal(0, dlg.Confirms);
            Assert.Contains("Imported 2", dlg.Message);
            Assert.Equal(60, vm.Session.Project.GetPalette(4, 0).Tracks[0].Steps[0].Notes.Single().Note);
        });

    [Fact]
    public async Task Overwriting_non_init_slots_asks_first_and_can_be_declined()
        => await WithVm(async (vm, dlg, dir) =>
        {
            var a = Write(dir, "a.syx", "ONE.");
            dlg.Mode = ImportTargetMode.StartingAt; dlg.Bank = 0; dlg.Slot = 0;      // a factory slot
            string before = vm.Session.Project.GetName(0, 0);
            dlg.ConfirmAnswer = false;
            await vm.ImportAmbientPathsAsync([a]);
            Assert.Equal(1, dlg.Confirms);
            Assert.Equal(before, vm.Session.Project.GetName(0, 0));
            dlg.ConfirmAnswer = true;
            await vm.ImportAmbientPathsAsync([a]);
            Assert.Equal("ONE.", vm.Session.Project.GetName(0, 0).TrimEnd());
        });

    [Fact]
    public async Task Unreadable_files_are_reported_and_do_not_break_the_import()
        => await WithVm(async (vm, dlg, dir) =>
        {
            var junk = Path.Combine(dir, "junk.syx"); File.WriteAllBytes(junk, [1, 2, 3]);
            var ok = Write(dir, "ok.syx", "GOOD");
            await vm.ImportAmbientPathsAsync([junk, ok]);
            Assert.Equal(2, dlg.FilesSeen);
            Assert.Equal("GOOD", vm.Session.Project.GetName(4, 0).TrimEnd());
            Assert.Contains("1 file(s) could not be read", dlg.Message);
        });
}
