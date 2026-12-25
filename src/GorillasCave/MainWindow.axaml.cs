using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using GorillasCave.Show;

namespace GorillasCave;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        // Tunnel so the presenter's keys work no matter which button last had the mouse.
        AddHandler(KeyDownEvent, OnPresenterKey, RoutingStrategies.Tunnel);
    }

    public bool StartFullScreen { get; init; }

    private ShowViewModel? ShowModel => DataContext as ShowViewModel;

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        if (StartFullScreen) WindowState = WindowState.FullScreen;
    }

    private void OnPresenterKey(object? sender, KeyEventArgs e)
    {
        if (ShowModel is not { } show) return;

        // While someone is typing (the golem room), only the keys that can't be typed get through.
        bool typing = e.Source is TextBox || FocusManager?.GetFocusedElement() is TextBox;
        var command = PresenterKeys.Map(e.Key, typing);

        switch (command.Action)
        {
            case PresenterAction.None:
                return;
            case PresenterAction.Ignore:
                break;
            case PresenterAction.ToggleFullScreen:
                ToggleFullScreen();
                break;
            case PresenterAction.Dismiss:
                // Close the help or leave the text box. Never leaves full screen: clickers send Escape too.
                if (show.IsHelpOpen) show.IsHelpOpen = false;
                else if (show.Crowd != null) show.CloseCrowd();
                else if (show.Current is WalkViewModel walk) walk.CancelRoute();
                else if (typing) Focus();
                break;
            case PresenterAction.ToggleHelp:
                show.ToggleHelp();
                break;
            case PresenterAction.Next:
                show.IsHelpOpen = false;
                show.Next();
                break;
            case PresenterAction.Back:
                show.IsHelpOpen = false;
                show.Back();
                break;
            case PresenterAction.Map:
                show.OpenMap();
                break;
            case PresenterAction.Title:
                show.GoToTitle();
                break;
            case PresenterAction.Reset:
                show.ResetRoom();
                break;
            case PresenterAction.JumpToLevel:
                show.JumpToLevel(command.Level);
                break;
            case PresenterAction.Notes: ToggleNotes(show); break;
            case PresenterAction.Music: show.ToggleMusic(); break;
            case PresenterAction.Timing: show.Timing(); break;
            case PresenterAction.AreaRoute:
                if (!show.IsHelpOpen && show.Crowd == null && show.Current is WalkViewModel area) area.ChooseRoute();
                break;
            case PresenterAction.ChangePace: show.CyclePace(); break;
            case PresenterAction.Vault: show.JumpToVault(); break;
            case PresenterAction.Crowd: show.CrowdMoment(); break;
            case PresenterAction.ToggleSound:
                show.ToggleSound();
                break;
            case PresenterAction.VolumeDown:
                show.ChangeVolume(-1);
                break;
            case PresenterAction.VolumeUp:
                show.ChangeVolume(1);
                break;
        }

        e.Handled = true;
    }

    private Window? _notes;

    private void ToggleNotes(ShowViewModel show)
    {
        if (_notes != null) { _notes.Close(); return; }
        var stage = Screens.ScreenFromWindow(this);
        var other = stage == null ? null : Screens.All.FirstOrDefault(s => s.Bounds != stage.Bounds);
        if (other == null) { show.NoSecondScreen(); return; }
        var time = new TextBlock { FontSize = 24, Foreground = Avalonia.Media.Brushes.Gold };
        var notes = new TextBlock { FontSize = 29, Foreground = Avalonia.Media.Brushes.White };
        void Refresh()
        {
            time.Text = show.TimeCheck;
            notes.Text = show.PresenterNote;
        }
        Refresh();
        _notes = new Window
        {
            Title = "KidzMash presenter notes", Width = 600, Height = 300,
            Position = other.WorkingArea.Position + new Avalonia.PixelPoint(24, 24),
            WindowStartupLocation = WindowStartupLocation.Manual,
            ShowActivated = false,
            Background = Avalonia.Media.Brush.Parse("#19172E"),
            Content = new StackPanel { Margin = new Avalonia.Thickness(22), Spacing = 20, Children = { time, notes } }
        };
        var timer = new Avalonia.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        timer.Tick += (_, _) =>
        {
            if (_notes == null || Screens.All.Count < 2 || Screens.ScreenFromWindow(_notes) == Screens.ScreenFromWindow(this))
                _notes?.Close();
            else Refresh();
        };
        _notes.Closed += (_, _) => { timer.Stop(); _notes = null; };
        _notes.Show(this);
        if (_notes != null) timer.Start();
    }

    private void ToggleFullScreen() =>
        WindowState = WindowState == WindowState.FullScreen ? WindowState.Normal : WindowState.FullScreen;
}
