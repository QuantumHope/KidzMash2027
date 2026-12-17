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

        switch (e.Key)
        {
            case Key.F11:
            case Key.F when !typing:
                ToggleFullScreen();
                break;
            case Key.Escape:
                if (show.IsHelpOpen) show.IsHelpOpen = false;
                else if (typing) Focus();
                else if (WindowState == WindowState.FullScreen) WindowState = WindowState.Normal;
                break;
            case Key.F1:
            case Key.H when !typing:
                show.ToggleHelp();
                break;
            case Key.PageDown:
            case Key.Right or Key.Space or Key.Enter or Key.N when !typing:
                show.IsHelpOpen = false;
                show.Next();
                break;
            case Key.PageUp:
            case Key.Left or Key.Back or Key.B when !typing:
                show.IsHelpOpen = false;
                show.Back();
                break;
            case Key.M when !typing:
                show.OpenMap();
                break;
            case Key.Home when !typing:
                show.GoToTitle();
                break;
            case Key.R when !typing:
                show.ResetRoom();
                break;
            case >= Key.D1 and <= Key.D9 when !typing:
                show.JumpToRoom(e.Key - Key.D1);
                break;
            case >= Key.NumPad1 and <= Key.NumPad9 when !typing:
                show.JumpToRoom(e.Key - Key.NumPad1);
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void ToggleFullScreen() =>
        WindowState = WindowState == WindowState.FullScreen ? WindowState.Normal : WindowState.FullScreen;
}
