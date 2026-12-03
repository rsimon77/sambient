using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Sambient.App.Settings;
using Sambient.Engine;

namespace Sambient.App.ViewModels;

/// <summary>Front-panel state: the drawer (tab strip under the sequencer), the UI scale and the LCD display.</summary>
public partial class MainViewModel
{
    // ------------------------------------------------------------ drawer

    /// <summary>Settings keys of the drawer tabs, in tab order.</summary>
    public static readonly string[] DrawerKeys = ["steps", "roll", "patterns", "song", "tuning", "midi", "sampling", "keyboard"];
    private static readonly string[] DrawerNames = ["STEPS", "PIANO ROLL", "PATTERNS", "SONG", "TUNING", "MIDI", "SAMPLING", "KEYBOARD"];

    public ObservableCollection<SelectorItemViewModel> DrawerTabs { get; } = new();
    /// <summary>Index into <see cref="DrawerKeys"/> of the visible drawer panel.</summary>
    [ObservableProperty] private int _selectedDrawer;
    /// <summary>False collapses the drawer to its tab strip.</summary>
    [ObservableProperty] private bool _drawerOpen = true;

    public bool IsDrawerSteps => DrawerOpen && SelectedDrawer == 0;
    public bool IsDrawerRoll => DrawerOpen && SelectedDrawer == 1;
    public bool IsDrawerPatterns => DrawerOpen && SelectedDrawer == 2;
    public bool IsDrawerSong => DrawerOpen && SelectedDrawer == 3;
    public bool IsDrawerTuning => DrawerOpen && SelectedDrawer == 4;
    public bool IsDrawerMidi => DrawerOpen && SelectedDrawer == 5;
    public bool IsDrawerSampling => DrawerOpen && SelectedDrawer == 6;
    public bool IsDrawerKeyboard => DrawerOpen && SelectedDrawer == 7;
    /// <summary>The drawer takes the height of the voice section (hidden meanwhile): for the piano roll, which needs room. Follows the PIANO ROLL tab automatically.</summary>
    [ObservableProperty] private bool _drawerMaximized;
    public string DrawerMaxText => DrawerMaximized ? "MIN" : "MAX";
    public string DrawerToggleText => DrawerOpen ? "▾" : "▴";

    // The backing fields are set directly on purpose: the generated setters would call the (not yet created) sequencer.
#pragma warning disable MVVMTK0034
    private void InitUi()
    {
        for (int i = 0; i < DrawerKeys.Length; i++)
            DrawerTabs.Add(new SelectorItemViewModel(i, DrawerNames[i], SelectDrawer, "drawer." + DrawerKeys[i]));
        int idx = Math.Max(0, Array.IndexOf(DrawerKeys, _settings.DrawerTab));
        _selectedDrawer = idx;
        _drawerOpen = _settings.IsExpanded("drawer", true);
        if (idx == 0) _pianoRollView = false;
        else if (idx == 1) _pianoRollView = true;
        _keyboardVisible = idx == 7 && _drawerOpen;
        _drawerMaximized = idx == 1;
        foreach (var t in DrawerTabs) t.IsSelected = t.Value == idx;
        _uiScale = Array.IndexOf(AppSettings.UiScaleSteps, _settings.UiScale) >= 0 ? _settings.UiScale : 100;
        _spectrumMaster = _settings.SpectrumMaster;
    }
#pragma warning restore MVVMTK0034

    /// <summary>Selects a drawer tab (clicking the selected tab of a collapsed drawer reopens it).</summary>
    public void SelectDrawer(int index)
    {
        index = Math.Clamp(index, 0, DrawerKeys.Length - 1);
        if (index == SelectedDrawer && !DrawerOpen) { DrawerOpen = true; return; }
        SelectedDrawer = index;
        if (!DrawerOpen) DrawerOpen = true;
    }

    partial void OnSelectedDrawerChanged(int value)
    {
        foreach (var t in DrawerTabs) t.IsSelected = t.Value == value;
        _settings.DrawerTab = DrawerKeys[Math.Clamp(value, 0, DrawerKeys.Length - 1)];
        MarkSettingsDirty();
        DrawerMaximized = value == 1;                    // the roll gets the voice section's height, the other tabs give it back
        // STEPS / PIANO ROLL are the two views of the same sequencer state
        if (value == 0 && PianoRollView) PianoRollView = false;
        else if (value == 1 && !PianoRollView) PianoRollView = true;
        RefreshDrawerState();
    }

    partial void OnDrawerOpenChanged(bool value)
    {
        _settings.Expanders["drawer"] = value;
        MarkSettingsDirty();
        RefreshDrawerState();
    }

    partial void OnDrawerMaximizedChanged(bool value) { OnPropertyChanged(nameof(DrawerMaxText)); OnPropertyChanged(nameof(SpectrumActive)); }

    [RelayCommand] private void ToggleDrawerMax() => DrawerMaximized = !DrawerMaximized;

    private void RefreshDrawerState()
    {
        foreach (var n in new[] { nameof(IsDrawerSteps), nameof(IsDrawerRoll), nameof(IsDrawerPatterns), nameof(IsDrawerSong),
                     nameof(IsDrawerTuning), nameof(IsDrawerMidi), nameof(IsDrawerSampling), nameof(IsDrawerKeyboard), nameof(DrawerToggleText) })
            OnPropertyChanged(n);
        KeyboardVisible = IsDrawerKeyboard;              // the on-screen keyboard lives in the KEYBOARD tab
    }

    [RelayCommand] private void ToggleDrawer() => DrawerOpen = !DrawerOpen;

    /// <summary>Called when <see cref="PianoRollView"/> is changed from elsewhere (commands, tests): the drawer follows.</summary>
    private void SyncDrawerToRollView(bool roll)
    {
        if (SelectedDrawer is 0 or 1 && SelectedDrawer != (roll ? 1 : 0)) SelectedDrawer = roll ? 1 : 0;
    }

    // ------------------------------------------------------------ UI scale

    [ObservableProperty] private int _uiScale = 100;
    public IReadOnlyList<int> UiScaleOptions => AppSettings.UiScaleSteps;
    public double UiScaleFactor => UiScale / 100.0;

    partial void OnUiScaleChanged(int value)
    {
        _settings.UiScale = value;
        MarkSettingsDirty();
        OnPropertyChanged(nameof(UiScaleFactor));
    }

    [RelayCommand]
    private void ZoomIn()
    {
        int i = Array.IndexOf(AppSettings.UiScaleSteps, UiScale);
        if (i < AppSettings.UiScaleSteps.Length - 1) UiScale = AppSettings.UiScaleSteps[i + 1];
    }

    [RelayCommand]
    private void ZoomOut()
    {
        int i = Array.IndexOf(AppSettings.UiScaleSteps, UiScale);
        if (i > 0) UiScale = AppSettings.UiScaleSteps[i - 1];
    }

    [RelayCommand] private void ZoomReset() => UiScale = 100;

    // ------------------------------------------------------------ LCD

    private const int LcdTouchTicks = 60;               // ~2 s at the 30 Hz UI timer
    private int _lcdTouchLeft;
    private string _lcdTouchText = "";

    /// <summary>Second LCD line: "L2 PAD   90 BPM", or the last touched parameter ("CUTOFF  1.2 kHz") for ~2 s after a change.</summary>
    [ObservableProperty] private string _lcdLine2 = "";
    /// <summary>True while <see cref="LcdLine2"/> shows a touched parameter (the LCD highlights it).</summary>
    [ObservableProperty] private bool _lcdTouched;

    /// <summary>Shows a parameter name and its value on the LCD for ~2 s (knobs, list parameters, tempo ...).</summary>
    internal void ParamTouched(string label, string value)
    {
        _lcdTouchText = value.Length == 0 ? label : $"{label}  {value}";
        _lcdTouchLeft = LcdTouchTicks;
        RefreshLcd();
    }

    private void RefreshLcd()
    {
        if (_lcdTouchLeft > 0)
        {
            LcdTouched = true;
            LcdLine2 = _lcdTouchText;
            return;
        }
        LcdTouched = false;
        int l = Math.Clamp(SelectedLayerIndex, 0, ParameterStore.MaxLayers - 1);
        LcdLine2 = $"L{l + 1} {DefaultPatch.LayerNames[l]}   {Bpm ?? 0:0} BPM";
    }

    private void TickLcd()
    {
        if (_lcdTouchLeft > 0) _lcdTouchLeft--;
        RefreshLcd();
    }

    private void TrackTouch(ParamChoiceViewModel c, string? label = null) => c.UserChanged += o => ParamTouched(label ?? c.Label, o.Text);
}
