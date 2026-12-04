using Sambient.Seq;
using Sambient.Seq.Import;

namespace Sambient.App.Projects;

public enum UnsavedChoice { Save, DontSave, Cancel }

/// <summary>The dialogs the project commands need (implemented over Avalonia windows; faked in tests).</summary>
public interface IProjectDialogs
{
    /// <summary>"Save changes to X before &lt;action&gt;?"</summary>
    Task<UnsavedChoice> AskUnsavedAsync(string projectName, string action);
    Task<string?> PickOpenPathAsync(string initialDirectory);
    Task<string?> PickSavePathAsync(string initialDirectory, string suggestedFileName);
    /// <summary>"Restore unsaved changes?" after a crash.</summary>
    Task<bool> AskRestoreAsync(AutosaveInfo info);
    /// <summary>File picker for Ambient Ø exports (.syx / .zip, multi-select); null when cancelled.</summary>
    Task<IReadOnlyList<string>?> PickImportPathsAsync(string initialDirectory);
    /// <summary>File picker for native preset packs (.sambientpack, multi-select); null when cancelled.</summary>
    Task<IReadOnlyList<string>?> PickPresetPackPathsAsync(string initialDirectory) => Task.FromResult<IReadOnlyList<string>?>(null);
    /// <summary>The import dialog: the patterns found and the target slots; null when cancelled.</summary>
    Task<ImportPlan?> ChooseAmbientImportAsync(Project project, IReadOnlyList<AmbientFileResult> files);
    Task<bool> ConfirmAsync(string title, string message, string okText);
    Task ShowMessageAsync(string title, string message);
}
