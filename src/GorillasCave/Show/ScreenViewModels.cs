using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Threading;
using GorillasCave.Audio;
using GorillasCave.Rooms;

namespace GorillasCave.Show;

public sealed partial class TitleViewModel(ShowViewModel show) : ObservableObject
{
    public ShowViewModel Show { get; } = show;

    public string Warnings => string.Join("  ", Show.ConfigWarnings);

    public bool HasWarnings => Show.ConfigWarnings.Count > 0;

    [RelayCommand]
    private void Start() => Show.Next();
}

public sealed partial class CaveKey(LessonIdea idea) : ObservableObject
{
    public LessonIdea Idea => idea;
    public string Sprite => Idea switch
    {
        LessonIdea.Test => "key_test",
        LessonIdea.Debug => "key_logic",
        _ => "key_safety"
    };
    public string Label => Idea switch
    {
        LessonIdea.Test => "Test it",
        LessonIdea.Debug => "Hunt bugs",
        LessonIdea.Safety => "Think ahead",
        _ => throw new ArgumentOutOfRangeException()
    };
    [ObservableProperty] public partial bool Collected { get; internal set; }
}

/// <summary>One stop on the dungeon map.</summary>
public sealed record MapNode(int Index, int Number, string Name, bool IsDone, bool IsNext, double X, double Y)
{
    public string NumberText => Number == 0 ? "INTRO" : Number.ToString();
    public bool IsLocked => !IsDone && !IsNext;
}

public sealed partial class MapViewModel : ObservableObject
{
    public MapViewModel(ShowViewModel show)
    {
        Show = show;
        int count = show.Rooms.Count;
        int next = show.NextRoomIndex;
        double left = 150, right = 1090;
        double step = count > 1 ? (right - left) / (count - 1) : 0;
        Nodes = new ObservableCollection<MapNode>(show.Rooms.Select((room, i) =>
            new MapNode(i, room.Level, room.Name, show.IsDone(i), i == next, count > 1 ? left + i * step : 640, i % 2 == 0 ? 284 : 466)));

        var focus = Nodes.FirstOrDefault(n => n.IsNext) ?? Nodes[^1];
        // The gorilla stands just above the door it's heading for.
        GorillaX = focus.X - 48;
        GorillaY = focus.Y - 124;
        int completed = show.CompletedCount;
        int remaining = Nodes.Count(n => n.Number > 0 && !n.IsDone && !show.IsSkipped(n.Index));
        Subtitle = Nodes.Any(n => show.IsSkipped(n.Index)) ? $"{completed} down, {remaining} to go on your route."
            : next == count ? "Every level done. Time to escape!"
            : show.LevelCount == 0 ? "Start at the glowing door."
            : completed == 0 ? $"{NumberWord(show.LevelCount)} {(show.LevelCount == 1 ? "level" : "levels")}. Start at the glowing door."
            : $"{completed} down, {show.LevelCount - completed} to go. Head for the glowing door.";
        EnterText = next == count ? "Escape the cave!"
            : show.Rooms[next].Level == 0 ? "Enter the cave" : $"Enter level {show.Rooms[next].Level}";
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

/// <summary>The side-scrolling walk between rooms: the gorilla leads the party while the cave slides past.</summary>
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
        LevelText = room.Level == 0 ? "INTRODUCTION" : $"LEVEL {room.Level} OF {show.LevelCount}";
        RoomName = room.Name;
        Chapter = room.Chapter;
        Challenge = room.Id.ToLowerInvariant() switch
        {
            "potions" => "Bet my potions fool you!",
            "liars" => "Two clues. Still think you can beat me?",
            "deduction" => "Who gets paid to solve puzzles?",
            "blocks" => "My robot NEVER misses a banana!",
            "machines" => "I wrote this code. It’s PERFECT!",
            "doors" => "I NEVER switch. Never ever!",
            "golem" => "My golem NEVER tells secrets!",
            "morality" => "I taught this car everything I know!",
            "bigask" => "Careful what you wish for. Hee hee!",
            "treasure" => "Three keys... I forgot how to get in!",
            _ => "Catch me if you can, treasure hunters!",
        };
        var (sprite, name, line) = room.Id switch
        {
            "potions" => ("cap_a", "Max", "I brought a notebook. Let’s count the blues!"),
            "liars" => ("puffs_a", "Ada", "One clue at a time. Which doors can we cross out?"),
            "blocks" => ("puffs_a", "Ada", "Let’s be the robot. One step per clap!"),
            "machines" => ("scarf_a", "Bo", "If the robot eats the peel, can I have its lunch?"),
            "doors" => ("cap_a", "Max", "One lucky guess? Let’s try a hundred!"),
            "golem" => ("puffs_a", "Ada", "Does the guard even need to know the secret?"),
            "morality" => ("scarf_a", "Bo", "I call shotgun! Wait. Who taught it to drive?"),
            "treasure" => ("scarf_a", "Bo", "You locked yourself out of your own vault?"),
            "bigask" => ("puffs_a", "Ada", "What did we forget to tell the planner?"),
            _ => ("cap_a", "Max", "Let’s find out!")
        };
        Kid = sprite;
        Reply = $"{name}   ·   {line}";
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
    public Act Chapter { get; }
    public string ChapterTitle => Chapter.Title();
    public string Challenge { get; }
    public string Kid { get; }
    public string Reply { get; }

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
        double gorillaWorld = 480 + t * 840;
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
        room.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(Room.Hint)) Quip = null;
        };
    }

    public ShowViewModel Show { get; }
    public RoomViewModel Room { get; }
    public int Index { get; }

    public bool ShowContinue => Room.Level > 0;
    public string LevelLabel => Careers != null ? "CAMPFIRE  ·  " + Room.Chapter.Title().ToUpperInvariant()
        : Room.Level == 0 ? Room.Name.ToUpperInvariant()
        : $"LEVEL {Room.Level} · {Room.Name.ToUpperInvariant()}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Content), nameof(ShowingRoom), nameof(LevelLabel), nameof(KeySprite))]
    public partial CareerPage? Careers { get; private set; }

    public bool ShowingRoom => Careers is null;
    public string KeySprite => Show.Keys.FirstOrDefault(k => k.Idea == Careers?.Idea)?.Sprite ?? "key";
    public object Content => (object?)Careers ?? Room;

    public bool Advance()
    {
        if (Careers != null) return false;
        if (Room.Advance()) return true;
        // A custom room list can omit or rearrange puzzles. Camp only after the last one in each act.
        if (Room is DeductionViewModel || Show.RouteFrom(Index + 1).Any(i => Show.Rooms[i].Chapter == Room.Chapter)) return false;
        Careers = CareerPage.Camp(Room.Chapter);
        if (Careers != null)
        {
            var key = Show.Keys.Single(k => k.Idea == Careers.Idea);
            if (!key.Collected)
            {
                key.Collected = true;
                Award = $"Key earned!  {key.Label}";
                OnCued(Cue.Cheer);
                Show.Sound.KeyFanfare();
            }
        }
        return Careers != null;
    }

    [ObservableProperty] public partial string? Award { get; private set; }

    public void CloseCareers()
    {
        Careers = null;
        Award = null;
    }

    public string ContinueText => Show.Rooms.ElementAtOrDefault(Show.After(Index))?.Level switch
    {
        null => "Escape the cave!",
        0 => "Introduction",
        var level => $"On to level {level}"
    };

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
    public void Calm()
    {
        Mood = GorillaMood.Idle;
        Quip = null;
    }

    [ObservableProperty] public partial string? Quip { get; private set; }

    // Keep jokes on the result beat. A random blue sample isn't a correct answer.
    private string? VictoryLine() => Room switch
    {
        EntranceViewModel => "Whoa! You woke up the bats!",
        LiarsViewModel { Mystery: true } room => room.Case.Joke,
        LiarsViewModel => "Two clues?! I only have one brain!",
        BlocksViewModel => "Wait! Who taught it to count?!",
        MachinesViewModel => "You fixed lunch! Can you debug broccoli?",
        DoorsViewModel { HasSimulated: true } => "Can we delete those results?",
        DoorsViewModel => "Hey! That was my lunch!",
        GolemViewModel { Voting: true } => "Secret agent high five!",
        GolemViewModel { DoorOpen: true } => "Time to change my password...",
        GolemViewModel => "Psst! Your secret is showing!",
        MoralityViewModel => "No banana pancakes today!",
        BigAskViewModel => "The spiders are throwing their own party.",
        TreasureViewModel { Debugging: true } => "Now THAT is a key move!",
        TreasureViewModel { IsOpen: false } => "BROCCOLI?! I would NEVER!",
        TreasureViewModel => "Fine. But I get the peel!",
        _ => null,
    };

    private void OnCued(Cue cue)
    {
        // A room's timer can still be running after the presenter jumps away; it finishes quietly.
        if (!ReferenceEquals(Show.Current, this)) return;
        Show.Sound.Play(cue);
        var mood = MoodFor(cue);
        if (mood == GorillaMood.Idle) return;
        Quip = mood == GorillaMood.Cheer ? VictoryLine() : Room switch
        {
            MoralityViewModel => "Technically, it DID move!",
            MachinesViewModel => "I meant to put the peel in there.",
            BigAskViewModel => "Do spiders need eight party hats?",
            _ => null
        };
        Mood = Careers != null ? GorillaMood.Dance : Room switch
        {
            DoorsViewModel { HasSimulated: true } => GorillaMood.Tumble,
            MachinesViewModel or MoralityViewModel when cue == Cue.Oops => GorillaMood.Facepalm,
            LiarsViewModel when cue == Cue.Cheer => GorillaMood.Scratch,
            BlocksViewModel or BigAskViewModel when cue == Cue.Oops => GorillaMood.Sweat,
            _ => mood
        };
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

    [ObservableProperty] public partial bool Learning { get; set; }
}
