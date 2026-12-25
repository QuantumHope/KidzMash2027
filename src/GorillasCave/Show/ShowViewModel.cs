using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Audio;
using GorillasCave.Rooms;

namespace GorillasCave.Show;

/// <summary>
/// Runs the whole show: title, entrance, walks between rooms, then the finale.
/// The presenter mostly just presses Next; Back, Map and the number keys are there for detours.
/// </summary>
public sealed partial class ShowViewModel : ObservableObject
{
    private readonly RoomStageViewModel[] _stages;
    private readonly HashSet<int> _done = [];
    private TitleViewModel? _title;
    private DispatcherTimer? _toastTimer;

    public ShowViewModel(IReadOnlyList<RoomInfo> rooms, IReadOnlyList<string>? configWarnings = null, ISoundPlayer? sound = null)
    {
        Sound = sound ?? new SilentPlayer();
        int level = 0;
        Rooms = rooms.Select(info => RoomCatalog.Create(info,
            info.Id.Equals("entrance", StringComparison.OrdinalIgnoreCase) ? 0 : ++level)).ToList();
        LevelCount = level;
        SetPace(Pace.Standard);
        foreach (var room in Rooms) room.Attach(Rooms);
        foreach (var vault in Rooms.OfType<TreasureViewModel>())
            foreach (var key in vault.Keys)
                key.Token = Keys.Single(k => k.Idea == key.Idea);
        _stages = Rooms.Select((room, i) => new RoomStageViewModel(this, room, i)).ToArray();
        ConfigWarnings = configWarnings ?? [];
        Current = Title;
        SetMusic(true);
    }

    /// <summary>Where sounds go. Silent unless the app plugs in the speakers.</summary>
    public ISoundPlayer Sound { get; }

    /// <summary>A short note in the corner after the presenter changes the sound, like "Sound off".</summary>
    [ObservableProperty]
    public partial string? Toast { get; private set; }

    public IReadOnlyList<RoomViewModel> Rooms { get; }

    public IReadOnlyList<string> ConfigWarnings { get; }

    /// <summary>Turn off to make walks finish instantly (used for screenshots and tests).</summary>
    public bool AnimateWalks { get; set; } = true;

    [ObservableProperty]
    public partial object Current { get; private set; }

    [ObservableProperty]
    public partial bool IsHelpOpen { get; set; }

    public int Position { get; private set; }

    private TitleViewModel Title => _title ??= new TitleViewModel(this);

    private int FinalePosition => 2 + Rooms.Count * 2;
    private static int WalkPosition(int room) => 2 + room * 2;
    private static int RoomPosition(int room) => 3 + room * 2;

    public int NextRoomIndex => RouteFrom(0).FirstOrDefault(i => !_done.Contains(i), Rooms.Count);

    public IReadOnlyList<CaveKey> Keys { get; } =
    [
        new(LessonIdea.Test),
        new(LessonIdea.Debug),
        new(LessonIdea.Safety)
    ];

    public int LevelCount { get; }
    public int CompletedCount => _done.Count(i => Rooms[i].Level > 0);

    public bool IsDone(int room) => _done.Contains(room);

    public RoomStageViewModel Stage(int room) => _stages[room];

    [RelayCommand]
    public void Next()
    {
        if (Crowd != null) { AdvanceCrowd(); return; }
        if (Current is not FinaleViewModel) _clock.Start();
        switch (Current)
        {
            case TitleViewModel when NextRoomIndex == 0 && Rooms.FirstOrDefault() is EntranceViewModel entrance:
                entrance.ShowDangers(AnimateWalks);
                JumpToRoom(0);
                return;
            case FinaleViewModel finale:
                finale.Learning = true;
                return;
            case RoomStageViewModel stage when stage.Advance():
                return;
            case RoomStageViewModel:
                LeaveRoom();
                return;
            case WalkViewModel { EditingRoute: true } picker:
                picker.Apply();
                return;
            case WalkViewModel walk when !walk.IsDone:
                walk.Finish();
                return;
            case TitleViewModel:
            case MapViewModel:
                WalkToNextRoom();
                return;
        }

        if (Position < FinalePosition) GoTo(Position + 1);
    }

    [RelayCommand]
    public void Back()
    {
        if (Crowd != null) { CloseCrowd(); return; }
        switch (Current)
        {
            case FinaleViewModel { Learning: true } finale:
                finale.Learning = false;
                break;
            case RoomStageViewModel { Careers: not null } stage:
                stage.CloseCareers();
                break;
            case RoomStageViewModel stage:
                BackBefore(stage.Index);
                break;
            case WalkViewModel walk:
                if (walk.EditingRoute) walk.CancelRoute();
                else BackBefore(walk.Index);
                break;
            case FinaleViewModel:
                BackBefore(Rooms.Count);
                break;
            case MapViewModel:
                GoTo(0);
                break;
        }
    }

    /// <summary>Marks the current room as done and walks on to the next one (or the finale).</summary>
    public void LeaveRoom()
    {
        if (Current is not RoomStageViewModel stage) return;
        _done.Add(stage.Index);
        WalkTo(After(stage.Index));
    }

    [RelayCommand]
    public void OpenMap() => GoTo(1);

    [RelayCommand]
    public void GoToTitle() => GoTo(0);

    public void WalkTo(int room) => GoTo(WalkPosition(room));

    public void WalkToNextRoom()
    {
        int next = NextRoomIndex;
        GoTo(next < Rooms.Count ? WalkPosition(next) : FinalePosition);
    }

    public void JumpToLevel(int level)
    {
        if (level < 1 || level > LevelCount) return;
        JumpToRoom(_stages.First(stage => stage.Room.Level == level).Index);
    }

    /// <summary>Jumps straight into a room by its zero-based position, including the introduction.</summary>
    public void JumpToRoom(int room)
    {
        if (room >= 0 && room < Rooms.Count) GoTo(RoomPosition(room));
    }

    [RelayCommand]
    public void ResetRoom()
    {
        CloseCrowd();
        if (Current is not RoomStageViewModel stage) return;
        stage.CloseCareers();
        stage.Room.Reset();
        stage.Calm();
    }

    [RelayCommand]
    public void ToggleHelp() => IsHelpOpen = !IsHelpOpen;

    /// <summary>The S key: sound off, or back on at the same volume.</summary>
    public void ToggleSound()
    {
        Sound.Muted = !Sound.Muted;
        ShowToast(!Sound.HasOutput ? NoSpeakers : Sound.Muted ? "Sound off" : $"Sound on · {VolumePercent}%");
    }

    /// <summary>What the S, minus and plus keys say when the app found nothing to play sound through.</summary>
    public const string NoSpeakers = "No speakers found";

    /// <summary>The minus and plus keys: volume in steps of 10%. Turning it up also unmutes.</summary>
    public void ChangeVolume(int steps)
    {
        Sound.Volume = Math.Round(Math.Clamp(Sound.Volume + steps * 0.1, 0, 1), 1);
        if (steps > 0) Sound.Muted = false;
        ShowToast(!Sound.HasOutput ? NoSpeakers : Sound.Muted ? $"Sound off · {VolumePercent}%" : $"Volume {VolumePercent}%");
        if (!Sound.Muted) Sound.Play(Cue.Blip);
    }

    private int VolumePercent => (int)Math.Round(Sound.Volume * 100);

    private void ShowToast(string text)
    {
        Toast = text;
        _toastTimer?.Stop();
        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.6) };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer?.Stop();
            Toast = null;
        };
        _toastTimer.Start();
    }

    /// <summary>Back to the title with every room reset, ready for the next audience.</summary>
    public void Restart()
    {
        foreach (var room in Rooms) room.Reset();
        foreach (var stage in _stages)
        {
            stage.CloseCareers();
            stage.Calm();
        }
        foreach (var key in Keys) key.Collected = false;
        _clock.Reset();
        _done.Clear();
        _skipped.Clear();
        SetPace(Speed);
        GoTo(0);
    }

    public void GoTo(int position)
    {
        position = Math.Clamp(position, 0, FinalePosition);
        CloseCrowd();
        var previous = Current;
        if (previous is WalkViewModel oldWalk) oldWalk.Stop();
        // A gorilla still mid-cheer would replay that cheer the next time the room is shown.
        if (previous is RoomStageViewModel oldStage)
        {
            if (oldStage.Room is EntranceViewModel { IsRevealing: true } entrance)
                entrance.Advance(); // Settle the preview before leaving the room.
            oldStage.CloseCareers();
            oldStage.Calm();
        }
        Position = position;

        if (position == 0) Current = Title;
        else if (position == 1) Current = new MapViewModel(this);
        // The treasure room already ends on a fanfare, so the finale doesn't cheer over it.
        else if (position == FinalePosition) Current = new FinaleViewModel(this, cheer: previous is not RoomStageViewModel { Room: GorillasCave.Rooms.TreasureViewModel });
        else
        {
            int room = (position - 2) / 2;
            bool isWalk = (position - 2) % 2 == 0;
            Current = isWalk ? new WalkViewModel(this, room, AnimateWalks) : _stages[room];
        }
        if (Current is FinaleViewModel) _clock.Stop();
        else if (position >= 2) _clock.Start();
        SelectScore();
    }
}
