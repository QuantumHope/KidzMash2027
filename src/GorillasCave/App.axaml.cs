using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using GorillasCave.Show;

namespace GorillasCave;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var args = desktop.Args ?? [];
            var roomsPath = OptionValue(args, "--rooms") ?? RoomConfig.DefaultPath;
            var rooms = RoomConfig.Load(roomsPath, out var warnings);
            foreach (var warning in warnings) Console.Error.WriteLine(warning);

            desktop.MainWindow = new MainWindow
            {
                DataContext = new ShowViewModel(rooms, warnings),
                StartFullScreen = args.Contains("--fullscreen", StringComparer.OrdinalIgnoreCase),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static string? OptionValue(string[] args, string name)
    {
        int i = Array.FindIndex(args, a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }
}
