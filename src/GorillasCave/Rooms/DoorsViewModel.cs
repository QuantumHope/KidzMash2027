using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Rooms.Logic;
using GorillasCave.Audio;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

/// <summary>
/// Three Doors (the Monty Hall puzzle). Pick a door, the gorilla opens a door with a rotten banana, then the room
/// votes: stay or switch? After the reveal, play 100 quick rounds to show that switching wins about 2 in 3.
/// </summary>
public sealed partial class DoorsViewModel : RoomViewModel
{
    public const int SimulatedRounds = 100;
    private readonly Random _random;
    private MontyHallGame _game;
    private DispatcherTimer? _timer;
    private IEnumerator<int>? _animation;
    private bool _skipping;

    [ObservableProperty] public partial double HostX { get; set; }
    [ObservableProperty] public partial double HostY { get; set; }
    [ObservableProperty] public partial bool FacingLeft { get; set; }
    [ObservableProperty] public partial bool Laughing { get; set; }
    [ObservableProperty] public partial string HostSprite { get; set; } = "gorilla_a";
    private IReadOnlyList<(bool StayWon, bool SwitchWon)> _rounds = [];

    public DoorsViewModel() : this(new Random()) { }

    public DoorsViewModel(Random random)
    {
        _random = random;
        _game = new MontyHallGame(random);
        Doors = [new DoorSlot(0), new DoorSlot(1), new DoorSlot(2)];
        Reset();
    }

    public ObservableCollection<DoorSlot> Doors { get; }

    [ObservableProperty] public partial string Prompt { get; set; } = "";
    public bool ShowQuestion => IsChoosing || ShowThreeOdds;
    public bool ShowThreeOdds => ShowMoral && !ShowSeven;
    public IReadOnlyList<DoorSlot> ExampleDoors { get; } =
        Enumerable.Range(0, 7).Select(i => new DoorSlot(i) { IsPicked = i == 0 }).ToArray();

    [NotifyPropertyChangedFor(nameof(ShowQuestion), nameof(ShowThreeOdds))]
    [ObservableProperty] public partial bool ShowSeven { get; set; }
    [ObservableProperty] public partial bool ShowSevenOdds { get; set; }

    [NotifyPropertyChangedFor(nameof(ShowQuestion))]
    [ObservableProperty] public partial bool IsChoosing { get; set; }
    [ObservableProperty] public partial bool IsRevealed { get; set; }
    [ObservableProperty] public partial bool IsSimulating { get; set; }
    [ObservableProperty] public partial bool HasSimulated { get; set; }
    [NotifyPropertyChangedFor(nameof(ShowQuestion))]
    [ObservableProperty] public partial bool ShowMoral { get; set; }
    [ObservableProperty] public partial bool ShowSwitchOdds { get; set; }
    [ObservableProperty] public partial int RoundsPlayed { get; set; }
    [ObservableProperty] public partial int StayWins { get; set; }
    [ObservableProperty] public partial int SwitchWins { get; set; }
    [ObservableProperty] public partial string StayText { get; set; } = "";
    [ObservableProperty] public partial string SwitchText { get; set; } = "";

    partial void OnShowMoralChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowThreeOdds));
        NotifyTally();
    }
    public bool ShowTally => IsSimulating || (HasSimulated && !ShowMoral);
    public bool ShowDoors => !ShowTally && !ShowMoral;
    public bool CanSimulate => IsRevealed && !HasSimulated && !IsSimulating;
    public double StayBar => StayWins * 5;
    public double SwitchBar => SwitchWins * 5;

    partial void OnIsSimulatingChanged(bool value) => NotifyTally();
    partial void OnHasSimulatedChanged(bool value) => NotifyTally();
    partial void OnStayWinsChanged(int value) => OnPropertyChanged(nameof(StayBar));
    partial void OnSwitchWinsChanged(int value) => OnPropertyChanged(nameof(SwitchBar));

    private void NotifyTally()
    {
        OnPropertyChanged(nameof(ShowTally));
        OnPropertyChanged(nameof(ShowDoors));
        OnPropertyChanged(nameof(CanSimulate));
    }

    partial void OnIsRevealedChanged(bool value) => OnPropertyChanged(nameof(CanSimulate));

    public override bool Advance()
    {
        if (_animation != null)
        {
            _skipping = true;
            while (_animation != null) TickAnimation();
            _skipping = false;
        }
        else if (IsSimulating) FinishSimulation();
        else if (_game.Picked is null) Pick(Doors[0]);
        else if (IsChoosing) return true; // Only a door click can cast the final vote.
        else if (!HasSimulated) Simulate();
        else if (!ShowMoral)
        {
            Poll = null;
            ShowMoral = true;
            Prompt = "Staying wins only when we pick gold first.";
            Hint = "What if we picked a rotten banana first?";
        }
        else if (!ShowSwitchOdds)
        {
            ShowSwitchOdds = true;
            Prompt = "Yes! Switching wins twice as often.";
            Hint = "Picked rotten? The gorilla shows the other rotten one!";
            Play(Cue.Idea);
        }
        else if (Pace != Pace.Extended) return false;
        else if (!ShowSeven)
        {
            ShowSeven = true;
            Prompt = "What if we had 7 doors? Let's pick door 1.";
            Hint = "Would you bet on our door or all six other doors?";
        }
        else if (!ExampleDoors[1].IsOpen)
        {
            // An illustration only. Leave the original round and its random sequence alone.
            foreach (var door in ExampleDoors.Skip(1).Take(5)) door.IsOpen = true;
            Prompt = "The gorilla knows where the gold is. He shows 5 rotten bananas!";
            Hint = "If our first pick was rotten, where must the gold be?";
            Play(Cue.Rumble);
        }
        else if (!ShowSevenOdds)
        {
            ShowSevenOdds = true;
            Prompt = "If we picked rotten, the gold has to be behind door 7!";
            Hint = "6 of the 7 bananas are rotten. Switch to win on all 6!";
            Play(Cue.Idea);
        }
        else return false;
        return true;
    }

    [RelayCommand]
    private void Pick(DoorSlot door)
    {
        if (_animation != null || door.IsOpen || IsRevealed) return;
        if (_game.Picked is null)
        {
            int opened = _game.Pick(door.Number);
            door.IsPicked = true;
            Prompt = $"You picked door {door.Label}. The gorilla knows where the golden banana is!";
            Animate(FirstReveal(Doors[opened]));
        }
        else if (IsChoosing)
        {
            Poll?.Choose(door.IsPicked ? "Stay" : "Switch");
            IsChoosing = false;
            foreach (var d in Doors) d.IsPicked = d == door;
            Prompt = $"Let's see what's behind door {door.Label}!";
            Animate(FinalReveal(door));
        }
    }

    private void Animate(IEnumerable<int> frames)
    {
        Hint = "";
        _animation = frames.GetEnumerator();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
        _timer.Tick += (_, _) => TickAnimation();
        _timer.Start();
    }

    internal void TickAnimation()
    {
        if (_animation == null || _animation.MoveNext()) return;
        _timer?.Stop();
        _animation.Dispose();
        _animation = null;
    }

    private IEnumerable<int> FirstReveal(DoorSlot door)
    {
        foreach (var frame in Visit(door)) yield return frame;
        Poll = new Ballot("Cross arms to stay, swap hands to switch");
        IsChoosing = true;
        Prompt = "The gorilla always shows us a rotten banana.";
        Hint = $"Vote! Stay with door {_game.Picked + 1} or switch to door {_game.SwitchDoor + 1}?";
    }

    private IEnumerable<int> FinalReveal(DoorSlot choice)
    {
        bool switched = choice.Number != _game.Picked;
        var (door, won) = _game.Finish(switched);
        foreach (var frame in Visit(choice)) yield return frame;
        Prompt = won ? "You found the golden banana!" : "A rotten banana! Where's the golden one?";
        foreach (var frame in Visit(Doors.Single(d => !d.IsOpen))) yield return frame;
        IsRevealed = true;
        Prompt = won
            ? $"Door {door + 1} hid the golden banana! {(switched ? "Switching" : "Staying")} worked this time."
            : $"Door {door + 1} hid a rotten banana! The golden one was behind door {_game.PrizeDoor + 1}.";
        Hint = "Was that luck? Play 100 rounds to find out";
        Play(won ? Cue.Cheer : Cue.Oops);
    }

    private IEnumerable<int> Visit(DoorSlot door)
    {
        // The 144-pixel host stands in the gap to the left of each 140-pixel door.
        double target = 140 + door.Number * 290;
        FacingLeft = target < HostX;
        for (int i = 0; HostX != target; i++)
        {
            HostX += Math.Clamp(target - HostX, -16, 16);
            HostSprite = i / 4 % 2 == 0 ? "gorilla_b" : "gorilla_a";
            HostY = 455 - i % 4 * (4 - i % 4);
            if (!_skipping && i % 8 == 0) Play(Cue.Step);
            yield return i;
        }

        FacingLeft = false;
        HostSprite = "gorilla_a";
        HostY = 455;
        if (!_skipping) Play(Cue.Rumble);
        bool rotten = door.Number != _game.PrizeDoor;
        door.Behind = rotten ? "banana_rotten" : "banana_gold";
        for (int i = 1; i <= 10; i++)
        {
            door.PanelScale = 1 - i / 10.0;
            HostX = target + 18 * Math.Sin(Math.PI * i / 10);
            yield return i;
        }
        door.IsOpen = true;
        if (rotten)
        {
            Laughing = true;
            if (!_skipping) Play(Cue.Laugh);
            for (int i = 0; i < 24; i++)
            {
                HostSprite = i % 8 < 6 ? "gorilla_laugh" : "gorilla_a";
                HostY = 455 - 16 * Math.Abs(Math.Sin(Math.PI * i / 8));
                yield return i;
            }
            Laughing = false;
            HostSprite = "gorilla_a";
            HostY = 455;
        }
        else
        {
            for (int i = 0; i < 12; i++) yield return i;
        }
    }

    [RelayCommand]
    private void Simulate()
    {
        _rounds = MontyHallGame.Rounds(SimulatedRounds, _random);
        RoundsPlayed = StayWins = SwitchWins = 0;
        UpdateTallyText();
        IsSimulating = true;
        Prompt = "One gorilla always stays. One always switches. 100 rounds each!";
        Hint = "";
        _timer?.Stop();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        _timer.Tick += (_, _) =>
        {
            if (RoundsPlayed >= _rounds.Count)
            {
                FinishSimulation();
                return;
            }
            PlayRound(RoundsPlayed);
        };
        _timer.Start();
    }

    private void PlayRound(int i)
    {
        if (_rounds[i].StayWon) StayWins++;
        if (_rounds[i].SwitchWon) SwitchWins++;
        RoundsPlayed = i + 1;
        UpdateTallyText();
        if (IsSimulating && RoundsPlayed % 10 == 0) Play(Cue.Blip);
    }

    private void FinishSimulation()
    {
        _timer?.Stop();
        while (RoundsPlayed < _rounds.Count) PlayRound(RoundsPlayed);
        IsSimulating = false;
        HasSimulated = true;
        Prompt = $"After {SimulatedRounds} rounds: staying won {StayWins} times, switching won {SwitchWins}!";
        Hint = "Why does switching help?";
        Play(Cue.Cheer);
    }

    private void UpdateTallyText()
    {
        StayText = $"Stay: {StayWins}";
        SwitchText = $"Switch: {SwitchWins}";
    }

    [RelayCommand]
    private void Retry() => Reset();

    public override void Reset()
    {
        _timer?.Stop();
        _animation?.Dispose();
        _animation = null;
        HostX = 48;
        HostY = 455;
        HostSprite = "gorilla_a";
        Laughing = FacingLeft = false;
        _game = new MontyHallGame(_random);
        foreach (var d in Doors) d.Close();
        Poll = null;
        IsChoosing = IsRevealed = IsSimulating = HasSimulated = ShowMoral = ShowSwitchOdds = false;
        ShowSeven = ShowSevenOdds = false;
        foreach (var door in ExampleDoors) door.IsOpen = false;
        RoundsPlayed = StayWins = SwitchWins = 0;
        UpdateTallyText();
        Prompt = "One door hides the golden banana. Which door? Vote!";
        Hint = "Click the door the room picks";
    }
}

public sealed partial class DoorSlot(int number) : ObservableObject
{
    public int Number { get; } = number;
    public string Label => (Number + 1).ToString();

    public string ActionLabel => IsPicked ? "Stay" : "Switch";

    [NotifyPropertyChangedFor(nameof(ActionLabel))]
    [ObservableProperty] public partial bool IsPicked { get; set; }
    [ObservableProperty] public partial bool IsOpen { get; set; }
    [ObservableProperty] public partial string? Behind { get; set; }

    [ObservableProperty] public partial double PanelScale { get; set; } = 1;

    public void Close()
    {
        PanelScale = 1;
        IsOpen = false;
        IsPicked = false;
        Behind = null;
    }
}
