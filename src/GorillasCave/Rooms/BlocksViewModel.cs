using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Audio;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

/// <summary>The same little interpreter drives single steps, whole runs and the key robot.</summary>
public sealed partial class BlocksViewModel : RoomViewModel
{
    private readonly record struct Mission(int Target, int Count, int Stride, bool Equal, string Goal);
    private static readonly Mission[] Levels =
    [
        new(4, 3, 1, true, "Stop on the banana. Clap once per move!"),
        new(3, 3, 1, false, "The robot lands on lunch. Why won’t it eat?"),
        new(6, 2, 2, true, "Two tiles per jump. How many jumps to lunch?")
    ];
    private readonly bool _vault;
    private int _level;
    private Mission Puzzle => _vault ? new(4, 3, 2, true, "Reach the key. Watch the jump size!")
        : Levels[_level];
    public BlocksViewModel(bool vault = false)
    {
        _vault = vault;
        Reset();
    }

    [ObservableProperty] public partial int Count { get; private set; }
    [ObservableProperty] public partial int Stride { get; private set; }
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Test))] public partial bool Equal { get; private set; }
    [ObservableProperty, NotifyPropertyChangedFor(nameof(RobotX), nameof(TargetY))] public partial int Position { get; private set; }
    [ObservableProperty] public partial bool Solved { get; private set; }
    [ObservableProperty] public partial string Message { get; private set; } = "";
    [ObservableProperty] public partial int Line { get; private set; }
    private int _moves;
    private bool _finished;
    public bool Running { get; private set; }
    public void Tick()
    {
        if (Running) StepOnce();
    }

    public void Pause() => Running = false;
    public string Test => Equal ? "on target" : "off target";
    public string Action => _vault ? "Turn the key" : "Eat banana";
    public string Prize => _vault ? "key" : "banana_gold";
    public string Goal => Puzzle.Goal;
    public double RobotX => 24 + 88 * Position;
    public double TargetX => 28 + 88 * Puzzle.Target;
    public double TargetY => Position == Puzzle.Target ? 59 : 127;
    public double ArrowY => 38 + 68 * Line;

    private void Load()
    {
        (Count, Stride, Equal) = (Puzzle.Count, Puzzle.Stride, Puzzle.Equal);
        OnPropertyChanged(nameof(Goal));
        OnPropertyChanged(nameof(TargetX));
        Rewind();
    }

    public override void Reset()
    {
        _level = 0;
        Load();
    }

    private void Rewind()
    {
        Running = Solved = _finished = false;
        _moves = Position = Line = 0;
        Message = "Predict the last tile. Then run the code.";
        Hint = "Tap a gold value to change it • Next steps through";
    }

    partial void OnLineChanged(int value) => OnPropertyChanged(nameof(ArrowY));

    [RelayCommand] private void ChangeCount() { Count = Count % 6 + 1; Rewind(); }
    [RelayCommand] private void ChangeStride() { Stride = 3 - Stride; Rewind(); }
    [RelayCommand] private void ChangeTest() { Equal = !Equal; Rewind(); }
    [RelayCommand] private void Again() => Rewind();

    [RelayCommand]
    private void Step()
    {
        Pause();
        StepOnce();
    }

    private void StepOnce()
    {
        if (_finished) Rewind();
        if (_moves < Count)
        {
            Line = 2;
            _moves++;
            if (Position + Stride > 6)
            {
                Finish(false, "Off the track! Try fewer or smaller jumps.");
                return;
            }
            Position += Stride;
            Message = $"Move {_moves} of {Count}   ·   Tile {Position}";
            Play(Cue.Blip);
            return;
        }
        bool onTarget = Position == Puzzle.Target;
        bool acts = onTarget == Equal;
        Line = acts ? 4 : 3;
        Finish(acts && onTarget, !onTarget
            ? $"Stopped on {Position}. The target is on {Puzzle.Target}."
            : !acts ? "Right tile, wrong test! Check the IF block."
            : _vault ? "Click! The robot turned the key!" : "CHOMP! The robot got its banana!");
    }

    private void Finish(bool success, string message)
    {
        Pause();
        _finished = true;
        Solved = success;
        Message = message;
        Hint = success ? "Next continues the adventure" : "Change a gold value or press Next for a fix";
        Play(success ? Cue.Cheer : Cue.Oops);
    }

    [RelayCommand]
    private void Run()
    {
        Rewind();
        Running = true;
        StepOnce();
    }

    public override bool Advance()
    {
        if (Running)
        {
            while (Running) Tick();
            return true;
        }
        if (Solved)
        {
            int limit = Pace switch { Pace.Short => 1, Pace.Standard => 2, _ => Levels.Length };
            if (_vault || _level + 1 >= limit) return false;
            _level++;
            Load();
        }
        else if (_finished)
        {
            Rewind();
            if (Puzzle.Target % Stride != 0) Stride = 1;
            Count = Puzzle.Target / Stride;
            Equal = true;
            Message = $"Try {Count} moves of {Stride}. Test ON target.";
        }
        else Step();
        return true;
    }
}
