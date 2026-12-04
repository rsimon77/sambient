using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using System.Windows.Input;
using Sambient.App.Controls;
using Sambient.App.Settings;
using Sambient.App.Tips;
using Sambient.App.ViewModels;

namespace Sambient.App.Views;

public partial class MainWindow : Window
{
    private ComputerKeyboard? _keys;
    private bool _closeConfirmed;
    private NativeMenuItem? _recentMenuItem;
    private readonly List<NativeMenuItem> _scaleItems = new();
    private const double BaseMinWidth = 1240, BaseMinHeight = 840;

    static MainWindow()
    {
        // A segmented choice (ListBox.seg: STEPS/PIANO ROLL, voice mode, structure, tools ...) re-selects its item whenever a
        // palette or layer is loaded; the ListBox then asks to bring that item into view, the request bubbles up to the page
        // ScrollViewer and the whole page jumps (user-reported bug). Segmented lists are always fully visible and never scroll,
        // so they stop the request here.
        Avalonia.Controls.Control.RequestBringIntoViewEvent.AddClassHandler<ListBox>((lb, e) =>
        {
            if (lb.Classes.Contains("seg")) e.Handled = true;
        });
    }

    public MainWindow()
    {
        InitializeComponent();

        // Tunnel so that mapped letter keys are consumed before a focused ComboBox can use them for type-ahead.
        AddHandler(KeyDownEvent, OnKeyDownTunnel, RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, OnKeyUpTunnel, RoutingStrategies.Tunnel);
        Deactivated += (_, _) => { ReleaseAllNotes(); Vm?.ReleaseSequencerHolds(); };
        Closing += OnWindowClosing;
        Opened += OnWindowOpened;

        DataContextChanged += (_, _) => AttachViewModel();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;

    private void AttachViewModel()
    {
        var vm = Vm;
        if (vm == null) return;

        // velocity 0 = the layer's fixed VELO parameter (computer keys have no velocity)
        _keys = new ComputerKeyboard(() => vm.KeyboardFirstNote, n => vm.PlayNote(n, 0), vm.StopNote, vm.ShiftKeyboardOctave);

        var piano = this.FindControl<PianoKeyboard>("Piano");
        if (piano != null)
        {
            piano.NoteOn += vm.PlayNote;
            piano.NoteOff += vm.StopNote;
        }

        // Shift+click on "Release holds" releases the holds of every layer (the Click event carries no modifiers).
        var release = this.FindControl<Button>("ReleaseHoldsButton");
        if (release != null)
        {
            bool shift = false;
            release.AddHandler(PointerPressedEvent, (_, e) => shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift), RoutingStrategies.Tunnel);
            release.Click += (_, _) =>
            {
                if (shift) vm.ReleaseAllHolds(); else vm.ReleaseHoldsCommand.Execute(null);
                shift = false;
            };
        }

        vm.Dialogs = new AvaloniaProjectDialogs(this);
        BuildFileMenu(vm);
        vm.RecentChanged += () => RebuildRecentMenu(vm);
        RebuildRecentMenu(vm);
        var projectMenu = this.FindControl<Button>("ProjectMenuButton");
        if (projectMenu != null) projectMenu.Flyout = BuildProjectFlyout(vm);
        var nameBox = this.FindControl<TextBox>("ProjectNameBox");
        if (nameBox != null)
        {
            nameBox.LostFocus += (_, _) => vm.CommitProjectName();
            nameBox.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Enter) { vm.CommitProjectName(); Focus(); e.Handled = true; }
                else if (e.Key == Key.Escape) { vm.ProjectNameEdit = vm.ProjectName; Focus(); e.Handled = true; }
            };
        }

        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.KeyboardVisible) && !vm.KeyboardVisible) ReleaseAllNotes();
            else if (e.PropertyName == nameof(MainViewModel.UiScale)) ApplyScale(vm);
            else if (e.PropertyName == nameof(MainViewModel.DrawerOpen)) UpdateDrawerRows(vm);
        };
        ApplyScale(vm);
        UpdateDrawerRows(vm);
    }

    // ------------------------------------------------------------ UI scale / drawer rows

    /// <summary>Scales the whole window content as a vector transform (crisp, not a bitmap zoom); the minimum window size scales with it.</summary>
    private void ApplyScale(MainViewModel vm)
    {
        double f = vm.UiScaleFactor;
        if (this.FindControl<LayoutTransformControl>("ScaleHost") is { } host) host.LayoutTransform = new ScaleTransform(f, f);
        double minW = BaseMinWidth * f, minH = BaseMinHeight * f;
        if (Screens?.ScreenFromWindow(this)?.WorkingArea is { Width: > 0 } wa)
        {
            double k = Screens.ScreenFromWindow(this)!.Scaling;
            minW = Math.Min(minW, wa.Width / k);
            minH = Math.Min(minH, wa.Height / k);
        }
        MinWidth = minW;
        MinHeight = minH;
        foreach (var item in _scaleItems) item.IsChecked = (int)item.CommandParameter! == vm.UiScale;
    }

    /// <summary>The drawer takes the free height; collapsed, a spacer row takes it instead.</summary>
    private void UpdateDrawerRows(MainViewModel vm)
    {
        if (this.FindControl<Grid>("Root") is not { } root) return;
        root.RowDefinitions[4].Height = vm.DrawerOpen ? GridLength.Star : GridLength.Auto;
        root.RowDefinitions[4].MinHeight = vm.DrawerOpen ? 90 : 0;
        root.RowDefinitions[6].Height = vm.DrawerOpen ? new GridLength(0) : GridLength.Star;
    }

    // ------------------------------------------------------------ File menu (system menu bar on macOS)

    private static KeyModifiers Cmd => OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;

    private void BuildFileMenu(MainViewModel vm)
    {
        NativeMenuItem Item(string header, ICommand command, Key key, KeyModifiers extra = KeyModifiers.None)
            => new(header) { Command = command, Gesture = new KeyGesture(key, Cmd | extra) };

        _recentMenuItem = new NativeMenuItem("Open Recent") { Menu = new NativeMenu() };
        var file = new NativeMenu
        {
            Item("New", vm.NewProjectCommand, Key.N),
            Item("Open\u2026", vm.OpenProjectCommand, Key.O),
            _recentMenuItem,
            new NativeMenuItemSeparator(),
            Item("Save", vm.SaveProjectCommand, Key.S),
            Item("Save As\u2026", vm.SaveProjectAsCommand, Key.S, KeyModifiers.Shift),
            new NativeMenuItem("Revert to Saved") { Command = vm.RevertProjectCommand },
            new NativeMenuItemSeparator(),
            new NativeMenuItem("Import Ambient Ø preset\u2026") { Command = vm.ImportAmbientCommand },
            new NativeMenuItem("Import Preset Pack\u2026") { Command = vm.ImportPresetPackCommand },
        };
        var view = BuildViewMenu(vm, Item);
        var root = new NativeMenu { new NativeMenuItem("File") { Menu = file }, new NativeMenuItem("View") { Menu = view } };
        NativeMenu.SetMenu(this, root);

        if (!OperatingSystem.IsMacOS())
        {
            // no system menu bar: the same shortcuts as window key bindings
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.N, Cmd), Command = vm.NewProjectCommand });
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.O, Cmd), Command = vm.OpenProjectCommand });
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.S, Cmd), Command = vm.SaveProjectCommand });
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.S, Cmd | KeyModifiers.Shift), Command = vm.SaveProjectAsCommand });
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.OemPlus, Cmd), Command = vm.ZoomInCommand });
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.OemMinus, Cmd), Command = vm.ZoomOutCommand });
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.D0, Cmd), Command = vm.ZoomResetCommand });
        }
    }

    /// <summary>View menu: Zoom In / Zoom Out / Actual Size (Cmd + / Cmd − / Cmd 0) and the radio list of the scale steps.</summary>
    private NativeMenu BuildViewMenu(MainViewModel vm, Func<string, ICommand, Key, KeyModifiers, NativeMenuItem> item)
    {
        var view = new NativeMenu
        {
            item("Zoom In", vm.ZoomInCommand, Key.OemPlus, KeyModifiers.None),
            item("Zoom Out", vm.ZoomOutCommand, Key.OemMinus, KeyModifiers.None),
            item("Actual Size", vm.ZoomResetCommand, Key.D0, KeyModifiers.None),
            new NativeMenuItemSeparator(),
        };
        _scaleItems.Clear();
        foreach (int step in AppSettings.UiScaleSteps)
        {
            int s = step;
            var mi = new NativeMenuItem($"{s} %") { ToggleType = NativeMenuItemToggleType.Radio, IsChecked = s == vm.UiScale, CommandParameter = s };
            mi.Click += (_, _) => vm.UiScale = s;
            _scaleItems.Add(mi);
            view.Items.Add(mi);
        }
        return view;
    }

    private void RebuildRecentMenu(MainViewModel vm)
    {
        if (_recentMenuItem?.Menu is not { } menu) return;
        menu.Items.Clear();
        if (vm.RecentFiles.Count == 0) { menu.Items.Add(new NativeMenuItem("No Recent Projects") { IsEnabled = false }); return; }
        foreach (var path in vm.RecentFiles)
        {
            var p = path;
            var item = new NativeMenuItem(Path.GetFileNameWithoutExtension(p));
            item.Click += (_, _) => _ = vm.OpenRecentAsync(p);
            menu.Items.Add(item);
        }
    }

    /// <summary>The compact project menu of the header (same entries as the File menu).</summary>
    private MenuFlyout BuildProjectFlyout(MainViewModel vm)
    {
        MenuItem Mi(string header, ICommand command, string topic)
        {
            var m = new MenuItem { Header = header, Command = command };
            Help.SetTopic(m, topic);
            return m;
        }
        var recent = new MenuItem { Header = "Recent" };
        Help.SetTopic(recent, "project.recent");
        void FillRecent()
        {
            recent.Items.Clear();
            if (vm.RecentFiles.Count == 0) recent.Items.Add(new MenuItem { Header = "No recent projects", IsEnabled = false });
            foreach (var path in vm.RecentFiles)
            {
                var p = path;
                var mi = new MenuItem { Header = Path.GetFileNameWithoutExtension(p) };
                ToolTip.SetTip(mi, p);
                mi.Click += (_, _) => _ = vm.OpenRecentAsync(p);
                recent.Items.Add(mi);
            }
        }
        FillRecent();
        vm.RecentChanged += FillRecent;
        var flyout = new MenuFlyout();
        flyout.Items.Add(Mi("New", vm.NewProjectCommand, "project.new"));
        flyout.Items.Add(Mi("Open\u2026", vm.OpenProjectCommand, "project.open"));
        flyout.Items.Add(recent);
        flyout.Items.Add(new Separator());
        flyout.Items.Add(Mi("Save", vm.SaveProjectCommand, "project.save"));
        flyout.Items.Add(Mi("Save As\u2026", vm.SaveProjectAsCommand, "project.saveas"));
        flyout.Items.Add(Mi("Revert to Saved", vm.RevertProjectCommand, "project.revert"));
        flyout.Items.Add(new Separator());
        flyout.Items.Add(Mi("Import Ambient Ø preset\u2026", vm.ImportAmbientCommand, "project.import"));
        flyout.Items.Add(Mi("Import Preset Pack\u2026", vm.ImportPresetPackCommand, "project.importpack"));
        return flyout;
    }

    // ------------------------------------------------------------ closing / startup

    private void OnWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        ReleaseAllNotes();
        var vm = Vm;
        if (_closeConfirmed || vm == null || !vm.HasUnsavedChanges) return;
        e.Cancel = true;                                   // ask first (Save / Don't Save / Cancel), then close again
        _ = ConfirmCloseAsync(vm);
    }

    private async Task ConfirmCloseAsync(MainViewModel vm)
    {
        bool ok;
        try { ok = await vm.ConfirmCloseAsync(); }
        catch (Exception) { ok = false; }
        if (!ok) return;
        _closeConfirmed = true;
        Close();
    }

    private async void OnWindowOpened(object? sender, EventArgs e)
    {
        try { if (Vm is { } vm) await vm.RunStartupChecksAsync(); }
        catch (Exception) { /* a failing startup check must never take the app down */ }
    }

    private void ReleaseAllNotes()
    {
        this.FindControl<PianoKeyboard>("Piano")?.ReleaseAll();
        _keys?.ReleaseAll();
    }

    private bool TextInputFocused() => TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is TextBox;

    private readonly HashSet<Key> _shortcutsDown = new();

    /// <summary>
    /// Transport / sequencer shortcuts (none of these keys is a piano key): Space play/stop, Shift+Space natural stop, R REC,
    /// M metronome, N PRM REC, Left/Right step cursor, Delete/Backspace clear step, 1-4 layer. Ignored while a text box has focus.
    /// </summary>
    private bool HandleShortcut(KeyEventArgs e)
    {
        var vm = Vm;
        if (vm == null) return false;
        var mods = e.KeyModifiers & ~KeyModifiers.Shift;
        if (mods != KeyModifiers.None) return false;
        bool shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        switch (e.Key)
        {
            case Key.Space: if (_shortcutsDown.Add(e.Key)) vm.TogglePlayStop(shift); return true;
            case Key.R when !shift: if (_shortcutsDown.Add(e.Key)) vm.ToggleRecCommand.Execute(null); return true;
            case Key.M when !shift: if (_shortcutsDown.Add(e.Key)) vm.ToggleMetroCommand.Execute(null); return true;
            case Key.N when !shift: if (_shortcutsDown.Add(e.Key)) vm.TogglePrmRecCommand.Execute(null); return true;
            case Key.Left: vm.MoveStepCursor(-1); return true;
            case Key.Right: vm.MoveStepCursor(1); return true;
            case Key.Delete or Key.Back: vm.ClearSelectedStep(); return true;
            case Key.D1 or Key.D2 or Key.D3 or Key.D4 when !shift:
                if (_shortcutsDown.Add(e.Key)) vm.SelectLayer(e.Key - Key.D1);
                return true;
        }
        return false;
    }

    private void OnKeyDownTunnel(object? sender, KeyEventArgs e)
    {
        if (_keys == null || TextInputFocused()) return;
        // the piano roll owns Delete / arrows / Cmd+A C V Z while it has focus (everything else falls through to the global shortcuts)
        if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is PianoRollControl roll && roll.HandleKeyDown(e)) { e.Handled = true; return; }
        if (HandleShortcut(e)) { e.Handled = true; return; }
        if (_keys.KeyDown(e)) e.Handled = true;
    }

    private void OnKeyUpTunnel(object? sender, KeyEventArgs e)
    {
        if (_shortcutsDown.Remove(e.Key)) { e.Handled = true; return; }
        if (_keys == null) return;
        if (_keys.KeyUp(e)) e.Handled = true;
    }

    protected override void OnClosed(EventArgs e)
    {
        (DataContext as IDisposable)?.Dispose();
        base.OnClosed(e);
    }
}
