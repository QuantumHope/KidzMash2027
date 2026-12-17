using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GorillasCave.Show;

/// <summary>
/// Runs the whole show: title, map, then a walk and a room for each level, then the finale.
/// The presenter mostly just presses Next; Back, Map and the number keys are there for detours.
/// </summary>
public sealed partial class ShowViewModel : ObservableObject
{
    private readonly RoomStageViewModel[] _stages;
    private readonly HashSet<int> _done = [];
    private TitleViewModel? _title;

    public ShowViewModel(IReadOnlyList<RoomInfo> rooms, IReadOnlyList<string>? configWarnings = null)
    {
        Rooms = rooms.Select((info, i) => RoomCatalog.Create(info, i + 1)).ToList();
        _stages = Rooms.Select((room, i) => new RoomStageViewModel(this, room, i)).ToArray();
        ConfigWarnings = configWarnings ?? [];
        Current = Title;
    }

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

    public int NextRoomIndex => Enumerable.Range(0, Rooms.Count).FirstOrDefault(i => !_done.Contains(i), Rooms.Count);

    public int CompletedCount => _done.Count;

    public bool IsDone(int room) => _done.Contains(room);

    public RoomStageViewModel Stage(int room) => _stages[room];

    [RelayCommand]
    public void Next()
    {
        switch (Current)
        {
            case RoomStageViewModel stage when stage.Room.Advance():
                return;
            case RoomStageViewModel:
                LeaveRoom();
                return;
            case WalkViewModel walk when !walk.IsDone:
                walk.Finish();
                return;
            case MapViewModel:
                WalkToNextRoom();
                return;
        }

        if (Position < FinalePosition) GoTo(Position + 1);
    }

    [RelayCommand]
    public void Back()
    {
        switch (Current)
        {
            case RoomStageViewModel stage:
                GoTo(stage.Index == 0 ? 1 : RoomPosition(stage.Index - 1));
                break;
            case WalkViewModel walk:
                GoTo(walk.Index == 0 ? 1 : RoomPosition(walk.Index - 1));
                break;
            case FinaleViewModel:
                GoTo(Rooms.Count > 0 ? RoomPosition(Rooms.Count - 1) : 1);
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
        GoTo(stage.Index + 1 < Rooms.Count ? WalkPosition(stage.Index + 1) : FinalePosition);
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

    /// <summary>Jumps straight into a room, skipping the walk. Used by the number keys.</summary>
    public void JumpToRoom(int room)
    {
        if (room >= 0 && room < Rooms.Count) GoTo(RoomPosition(room));
    }

    [RelayCommand]
    public void ResetRoom()
    {
        if (Current is RoomStageViewModel stage) stage.Room.Reset();
    }

    [RelayCommand]
    public void ToggleHelp() => IsHelpOpen = !IsHelpOpen;

    /// <summary>Back to the title with every room reset, ready for the next audience.</summary>
    public void Restart()
    {
        foreach (var room in Rooms) room.Reset();
        _done.Clear();
        GoTo(0);
    }

    public void GoTo(int position)
    {
        position = Math.Clamp(position, 0, FinalePosition);
        if (Current is WalkViewModel oldWalk) oldWalk.Stop();
        Position = position;

        if (position == 0) Current = Title;
        else if (position == 1) Current = new MapViewModel(this);
        else if (position == FinalePosition) Current = new FinaleViewModel(this);
        else
        {
            int room = (position - 2) / 2;
            bool isWalk = (position - 2) % 2 == 0;
            Current = isWalk ? new WalkViewModel(this, room, AnimateWalks) : _stages[room];
        }
    }
}
