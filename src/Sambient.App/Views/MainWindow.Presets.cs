using Avalonia.Controls;
using Avalonia.Interactivity;
using Sambient.App.ViewModels;

namespace Sambient.App.Views;

public partial class MainWindow
{
    private bool _presetPicking;

    private void OnPresetFlyoutOpened(object? sender, EventArgs e)
    {
        if (DataContext is MainViewModel vm) { vm.PresetFilter = ""; vm.RebuildPresetRows(); }
        if (sender is Flyout { Content: StackPanel sp } && sp.Children.OfType<TextBox>().FirstOrDefault() is { } box)
            Avalonia.Threading.Dispatcher.UIThread.Post(() => box.Focus());
    }

    /// <summary>A row of the preset list was clicked: apply the preset and close the list.</summary>
    private void OnPresetPicked(object? sender, SelectionChangedEventArgs e)
    {
        if (_presetPicking || sender is not ListBox lb || DataContext is not MainViewModel vm) return;
        if (lb.SelectedItem is not PresetRow { Preset: { } preset }) return;
        _presetPicking = true;
        try
        {
            vm.ApplyPreset(preset);
            lb.SelectedItem = null;
            (this.FindControl<Button>("PresetButton")?.Flyout as Flyout)?.Hide();
        }
        finally { _presetPicking = false; }
    }

    private async void OnSavePresetClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        string? name = await new PresetNameDialog("Save layer preset", vm.SuggestedPresetName).ShowAsync(this);
        if (name != null) vm.SaveLayerAsPreset(name);
    }

    private async void OnRenamePresetClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel { CurrentPreset: { IsFactory: false } cur } vm) return;
        string? name = await new PresetNameDialog("Rename layer preset", cur.Name, "Only user presets can be renamed.").ShowAsync(this);
        if (name != null) vm.RenameCurrentPreset(name);
    }

    private async void OnDeletePresetClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel { CurrentPreset: { IsFactory: false } cur } vm) return;
        int r = await new ChoiceDialog("Delete layer preset", $"Delete preset \"{cur.Name}\"?",
            "The preset is removed from your library. The layer keeps its current sound.", ["Delete", "Cancel"]).ShowDialog<int>(this);
        if (r == 0) vm.DeleteCurrentPreset();
    }
}
