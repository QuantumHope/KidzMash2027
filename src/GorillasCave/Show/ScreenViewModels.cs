using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Threading;
using GorillasCave.Audio;

namespace GorillasCave.Show;

public sealed partial class TitleViewModel(ShowViewModel show) : ObservableObject
{
    public ShowViewModel Show { get; } = show;

    public string Warnings => string.Join("  ", Show.ConfigWarnings);

    public bool HasWarnings => Show.ConfigWarnings.Count > 0;

    [RelayCommand]
    private void Start() => Show.Next();
}

/// <summary>One stop on the dungeon map.</summary>
public sealed record MapNode(int Index, int Number, string Name, bool IsDone, bool IsNext, double X, double Y)
{
    public string NumberText => Number.ToString();
    public bool IsLocked => !IsDone && !IsNext;
}

public sealed partial class MapViewModel : ObservableObject
{
    // Six slots across the map, winding up and down like a path through the cave.
    private static readonly double[] RowY = [340, 460, 330, 455, 335, 460, 330, 455, 335];

    public MapViewModel(ShowViewModel show)
    {
        Show = show;
        int count = show.Rooms.Count;
        int next = show.NextRoomIndex;
        double left = 150, right = 1090;
        double step = count > 1 ? (right - left) / (count - 1) : 0;
        Nodes = new ObservableCollection<MapNode>(show.Rooms.Select((room, i) =>
            new MapNode(i, i + 1, room.Name, show.IsDone(i), i == next, count > 1 ? left + i * step : 640, RowY[i % RowY.Length])));

        var focus = Nodes.FirstOrDefault(n => n.IsNext) ?? Nodes[^1];
        // The gorilla stands just above the door it's heading for.
        GorillaX = focus.X - 48;
        GorillaY = focus.Y - 124;
        Subtitle = show.CompletedCount == 0
            ? $"{NumberWord(count)} levels. Start at the glowing door."
            : show.CompletedCount >= count
                ? "Every level done. Time to escape!"
                : $"{show.CompletedCount} down, {count - show.CompletedCount} to go. Head for the glowing door.";
        EnterText = next < count ? $"Enter level {next + 1}" : "Escape the cave!";
    }

    public ShowViewModel Show { get; }
    public ObservableCollection<MapNode> Nodes { get; }
    public string Subtitle { get; }
    public string EnterText { get; }
    public double GorillaX { get; }
    public double GorillaY { get; }

    [RelayCommand]
    private void Enter() => Show.WalkToNextRoom();

    [RelayCommand]
    private void Open(MapNode node) => Show.WalkTo(node.Index);

    private static string NumberWord(int n) => n switch
    {
        1 => "One", 2 => "Two", 3 => "Three", 4 => "Four", 5 => "Five",
        6 => "Six", 7 => "Seven", 8 => "Eight", 9 => "Nine", _ => n.ToString(),
    };
}

/// <summary>The side-scrolling walk between rooms: the gorilla strolls right while the cave slides past.</summary>
public sealed partial class WalkViewModel : ObservableObject
{
    public const double WorldWidth = 1920;
    public const double Duration = 2.6;

    /// <summary>Seconds between footsteps. Matches the walking frames, more or less.</summary>
    public const double StepEvery = 0.32;

    private readonly DispatcherTimer? _timer;
    private DateTime _started;
    private int _steps;

    public WalkViewModel(ShowViewModel show, int index, bool animate = true)
    {
        Show = show;
        Index = index;
        var room = show.Rooms[index];
        LevelText = $"LEVEL {index + 1} OF {show.Rooms.Count}";
        RoomName = room.Name;
        UpdatePositions();

        if (animate)
        {
            _started = DateTime.UtcNow;
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
            _timer.Tick += (_, _) => Tick((DateTime.UtcNow - _started).TotalSeconds);
            _timer.Start();
            Show.Sound.Play(Cue.Step);
            _steps = 1;
        }
        else
        {
            Progress = 1;
        }
    }

    public ShowViewModel Show { get; }
    public int Index { get; }
    public string LevelText { get; }
    public string RoomName { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDone))]
    [NotifyPropertyChangedFor(nameof(IsWalking))]
    public partial double Progress { get; set; }

    public bool IsDone => Progress >= 1;
    public bool IsWalking => !IsDone;

    [ObservableProperty] public partial double ScrollX { get; set; }
    [ObservableProperty] public partial double GorillaX { get; set; }
    [ObservableProperty] public partial double DoorX { get; set; }
    [ObservableProperty] public partial double ExitDoorX { get; set; }
    [ObservableProperty] public partial double Torch1X { get; set; }
    [ObservableProperty] public partial double Torch2X { get; set; }
    [ObservableProperty] public partial double Torch3X { get; set; }
    [ObservableProperty] public partial double Torch4X { get; set; }

    partial void OnProgressChanged(double value) => UpdatePositions();

    private void UpdatePositions()
    {
        // Ease out so the gorilla slows down as it reaches the door.
        double t = 1 - Math.Pow(1 - Progress, 2);
        ScrollX = t * (WorldWidth - 1280);
        double gorillaWorld = 240 + t * 1080;
        GorillaX = gorillaWorld - ScrollX;
        DoorX = 1560 - ScrollX;
        ExitDoorX = 40 - ScrollX;
        Torch1X = 140 - ScrollX;
        Torch2X = 620 - ScrollX;
        Torch3X = 1100 - ScrollX;
        Torch4X = 1760 - ScrollX;
    }

    /// <summary>Moves the walk on to <paramref name="seconds"/> after it started, with a footstep whenever one is due.</summary>
    public void Tick(double seconds)
    {
        if (IsDone) return;
        Progress = Math.Min(1, seconds / Duration);
        int due = (int)(Math.Min(seconds, Duration - 0.1) / StepEvery) + 1;
        _steps = Math.Max(_steps, due - 1); // after a hiccup, one step rather than a drum roll
        while (_steps < due)
        {
            _steps++;
            Show.Sound.Play(Cue.Step);
        }
        if (Progress >= 1) Finish();
    }

    /// <summary>Skips to the end of the walk.</summary>
    public void Finish()
    {
        _timer?.Stop();
        Progress = 1;
    }

    public void Stop() => _timer?.Stop();

    [RelayCommand]
    private void GoIn() => Show.Next();
}

/// <summary>
/// The frame around a room: level name on top, map button and Continue button underneath,
/// and the gorilla in the corner, who cheers or groans along with the room's sounds.
/// </summary>
public sealed partial class RoomStageViewModel : ObservableObject
{
    public RoomStageViewModel(ShowViewModel show, RoomViewModel room, int index)
    {
        Show = show;
        Room = room;
        Index = index;
        room.Cued += OnCued;
    }

    public ShowViewModel Show { get; }
    public RoomViewModel Room { get; }
    public int Index { get; }

    public string LevelLabel => $"LEVEL {Index + 1} · {Room.Name.ToUpperInvariant()}";

    public string ContinueText => Index + 1 < Show.Rooms.Count ? $"On to level {Index + 2}" : "Escape the cave!";

    [ObservableProperty] public partial GorillaMood Mood { get; private set; }

    /// <summary>Goes up by one every time the gorilla reacts, so the same reaction twice still plays twice.</summary>
    [ObservableProperty] public partial int MoodStamp { get; private set; }

    /// <summary>How the gorilla takes each sound. Quiet sounds (a blip, a rumble) leave it be.</summary>
    public static GorillaMood MoodFor(Cue cue) => cue switch
    {
        Cue.Cheer or Cue.Treasure => GorillaMood.Cheer,
        Cue.Oops => GorillaMood.Oops,
        _ => GorillaMood.Idle,
    };

    /// <summary>Back to standing still, so the room shows a calm gorilla the next time it's on screen.</summary>
    public void Calm() => Mood = GorillaMood.Idle;

    private void OnCued(Cue cue)
    {
        // A room's timer can still be running after the presenter jumps away; it finishes quietly.
        if (!ReferenceEquals(Show.Current, this)) return;
        Show.Sound.Play(cue);
        var mood = MoodFor(cue);
        if (mood == GorillaMood.Idle) return;
        Mood = mood;
        MoodStamp++;
    }

    [RelayCommand]
    private void Continue() => Show.LeaveRoom();

    [RelayCommand]
    private void OpenMap() => Show.OpenMap();
}

public sealed partial class FinaleViewModel : ObservableObject
{
    public FinaleViewModel(ShowViewModel show, bool cheer = true)
    {
        Show = show;
        if (cheer) show.Sound.Play(Cue.Cheer);
    }

    public ShowViewModel Show { get; }

    [RelayCommand]
    private void Restart() => Show.Restart();
}
