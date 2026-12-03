using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Sambient.App.ViewModels;

namespace Sambient.App.Views;

public partial class SamplingPanel : UserControl
{
    private static readonly FilePickerFileType WavType = new("WAV audio") { Patterns = ["*.wav", "*.WAV"] };

    public SamplingPanel()
    {
        InitializeComponent();
        this.FindControl<Button>("ImportButton")!.Click += OnImportClick;
        this.FindControl<Button>("ExportButton")!.Click += OnExportClick;
        AttachedToVisualTree += (_, _) => (DataContext as MainViewModel)?.SamplingUi.RefreshDevices();
    }

    private SamplingPanelViewModel? Vm => (DataContext as MainViewModel)?.SamplingUi;

    private async void OnImportClick(object? sender, RoutedEventArgs e)
    {
        if (Vm is not { } vm || TopLevel.GetTopLevel(this) is not { } top) return;
        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = $"Import WAV into slot {vm.Slot}", AllowMultiple = false, FileTypeFilter = [WavType],
        });
        if (files.Count == 0 || files[0].TryGetLocalPath() is not { } path) return;
        await vm.ImportWavAsync(path);
    }

    private async void OnExportClick(object? sender, RoutedEventArgs e)
    {
        if (Vm is not { } vm || TopLevel.GetTopLevel(this) is not { } top) return;
        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = $"Export slot {vm.Slot} as WAV", SuggestedFileName = vm.SuggestedExportName, DefaultExtension = "wav", FileTypeChoices = [WavType],
        });
        if (file?.TryGetLocalPath() is { } path) vm.ExportWav(path);
    }
}
