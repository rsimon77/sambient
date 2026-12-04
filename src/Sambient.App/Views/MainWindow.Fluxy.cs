using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Sambient.App.ViewModels;

namespace Sambient.App.Views;

public partial class MainWindow
{
    private static readonly FilePickerFileType FluxWavType = new("WAV audio") { Patterns = ["*.wav", "*.WAV"] };

    /// <summary>LOAD in the FLUXY panel: pick a WAV file for the selected user source slot (the analysis runs off the UI thread).</summary>
    private async void OnFluxLoadClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Load WAV as FLUXY source", AllowMultiple = false, FileTypeFilter = [FluxWavType],
        });
        if (files.Count == 0 || files[0].TryGetLocalPath() is not { } path) return;
        await vm.ImportFluxWavAsync(path);
    }
}
