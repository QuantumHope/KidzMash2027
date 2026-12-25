using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using GorillasCave.Audio;
using GorillasCave.Rooms;
using GorillasCave.Rooms.Logic;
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

            // Sound starts muted with --mute (S turns it on). If no speaker is found the show just runs quietly.
            var sound = new SoundEffects(
                muted: args.Contains("--mute", StringComparer.OrdinalIgnoreCase),
                log: message => Console.Error.WriteLine(message));
            desktop.Exit += (_, _) => sound.Dispose();

            var show = new ShowViewModel(rooms, warnings, sound);
            if (Enum.TryParse<Pace>(OptionValue(args, "--pace"), true, out var pace) && Enum.IsDefined(pace))
                show.SetPace(pace);
            if (args.Contains("--no-music")) show.SetMusic(false);
            if (OptionValue(args, "--golem") is { } path)
            {
                var live = AzureGolem.Load(path, Environment.GetEnvironmentVariable("AZURE_OPENAI_API_KEY"));
                foreach (var room in show.Rooms.OfType<GolemViewModel>()) room.Configure(live);
            }

            desktop.MainWindow = new MainWindow
            {
                DataContext = show,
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
