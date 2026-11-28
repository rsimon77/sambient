using Avalonia.Controls;
using Avalonia.Interactivity;
using Sambient.App.ViewModels;
using Sambient.Dsp.Wavetables;

namespace Sambient.App.Views;

public partial class MainWindow
{
    /// <summary>WAVE combo context menu: "Rename WAVE…" (device WT.RN).</summary>
    private async void OnRenameWaveClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm || !vm.CanRenameWave) return;
        int w = vm.RenameWaveIndex;
        string def = WaveRecipes.TryGet(w, out var r) ? r.ShortName : $"W{w}";
        string? name = await new RenameWaveDialog(w, def, vm.CurrentWaveUserName).ShowAsync(this);
        if (name != null) vm.RenameCurrentWave(name);       // "" resets
    }

    private void OnResetWaveNameClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm && vm.CanRenameWave) vm.RenameCurrentWave(null);
    }
}
