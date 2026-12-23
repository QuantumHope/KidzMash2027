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

    private void ToggleFullScreen() =>
        WindowState = WindowState == WindowState.FullScreen ? WindowState.Normal : WindowState.FullScreen;
}
