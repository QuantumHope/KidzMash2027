using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Rooms.Logic;
using GorillasCave.Audio;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

/// <summary>
/// Three Doors (the Monty Hall puzzle). Pick a door, the gorilla opens a door with a bat, then the room
/// votes: stay or switch? After the reveal, play 100 quick rounds to show that switching wins about 2 in 3.
/// </summary>
public sealed partial class DoorsViewModel : RoomViewModel
{
    public const int SimulatedRounds = 100;
    private readonly Random _random;
    private MontyHallGame _game;
    private DispatcherTimer? _timer;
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
    [ObservableProperty] public partial bool IsChoosing { get; set; }
    [ObservableProperty] public partial bool IsRevealed { get; set; }
    [ObservableProperty] public partial bool IsSimulating { get; set; }
    [ObservableProperty] public partial bool HasSimulated { get; set; }
    [ObservableProperty] public partial bool ShowMoral { get; set; }
    [ObservableProperty] public partial int RoundsPlayed { get; set; }
    [ObservableProperty] public partial int StayWins { get; set; }
    [ObservableProperty] public partial int SwitchWins { get; set; }
    [ObservableProperty] public partial string StayText { get; set; } = "";
    [ObservableProperty] public partial string SwitchText { get; set; } = "";

    public bool ShowTally => IsSimulating || HasSimulated;
    public bool ShowDoors => !ShowTally;
    public bool CanSimulate => IsRevealed && !ShowTally;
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
        if (IsSimulating) FinishSimulation();
        else if (_game.Picked is null) Pick(Doors[0]);
        else if (IsChoosing) Stay();
        else if (!HasSimulated) Simulate();
        else if (!ShowMoral)
        {
            ShowMoral = true;
            Prompt = "Switching wins about 2 times out of 3! The gorilla's empty door was a clue.";
            Hint = "";
            Play(Cue.Idea);
        }
        else return false;
        return true;
    }

    [RelayCommand]
    private void Pick(DoorSlot door)
    {
        if (_game.Picked is not null) return;
        int opened = _game.Pick(door.Number);
        door.IsPicked = true;
        Doors[opened].Open("bat");
        Play(Cue.Rumble);
        IsChoosing = true;
        Prompt = $"You picked door {door.Number + 1}. The gorilla opens door {opened + 1}: a bat! Stay with {door.Number + 1}, or switch to {_game.SwitchDoor + 1}?";
        Hint = "Vote, then click Stay or Switch";
    }

    [RelayCommand]
    private void Stay() => Finish(false);

    [RelayCommand]
    private void Switch() => Finish(true);

    private void Finish(bool switchDoors)
    {
        if (!IsChoosing) return;
        var (door, won) = _game.Finish(switchDoors);
        foreach (var d in Doors) d.IsPicked = d.Number == door;
        foreach (var d in Doors.Where(d => !d.IsOpen))
            d.Open(d.Number == _game.PrizeDoor ? "chest" : "bat");
        IsChoosing = false;
        IsRevealed = true;
        Prompt = won
            ? $"Door {door + 1}: the golden banana! {(switchDoors ? "Switching" : "Staying")} worked this time."
            : $"Door {door + 1}: just a bat! The banana was behind door {_game.PrizeDoor + 1}.";
        Hint = "Was that luck? Play 100 rounds to find out";
        Play(won ? Cue.Cheer : Cue.Oops);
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
        Play(Cue.Cheer);
        Hint = "Press Next for the big idea";
    }

    private void UpdateTallyText()
    {
        StayText = $"Stay: {StayWins}";
        SwitchText = $"Switch: {SwitchWins}";
    }

    public override void Reset()
    {
        _timer?.Stop();
        _game = new MontyHallGame(_random);
        foreach (var d in Doors) d.Close();
        IsChoosing = IsRevealed = IsSimulating = HasSimulated = ShowMoral = false;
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

    [ObservableProperty] public partial bool IsPicked { get; set; }
    [ObservableProperty] public partial bool IsOpen { get; set; }
    [ObservableProperty] public partial string? Behind { get; set; }

    public string DoorSprite => IsOpen ? "door_open" : "door";

    partial void OnIsOpenChanged(bool value) => OnPropertyChanged(nameof(DoorSprite));

    public void Open(string behind)
    {
        Behind = behind;
        IsOpen = true;
    }

    public void Close()
    {
        IsOpen = false;
        IsPicked = false;
        Behind = null;
    }
}
