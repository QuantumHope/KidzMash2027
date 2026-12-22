using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Audio;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

public sealed partial class LiarsViewModel : RoomViewModel
{
    public IReadOnlyList<ClueDoor> Doors { get; } =
        [new(1, "star"), new(2, "key"), new(3, "star"), new(4, "key")];

    public LiarsViewModel() => Reset();

    [ObservableProperty] public partial string Prompt { get; set; } = "";
    [ObservableProperty] public partial bool FirstClue { get; set; }
    [ObservableProperty] public partial bool SecondClue { get; set; }
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenCommand))]
    public partial bool CanChoose { get; set; }

    public override bool Advance()
    {
        if (!SecondClue) RevealClue();
        else if (CanChoose) Open(Doors.Single(d => d.IsSafe));
        else return false;
        return true;
    }

    [RelayCommand]
    private void RevealClue()
    {
        if (!FirstClue)
        {
            FirstClue = true;
            Prompt = "Point to every door that could still be safe.";
            Hint = "Ask the second guardian";
            Play(Cue.Blip);
        }
        else if (!SecondClue)
        {
            SecondClue = CanChoose = true;
            Prompt = "Which door fits BOTH clues? How do you know?";
            Hint = "Click the door the kids choose";
            Play(Cue.Idea);
        }
    }

    [RelayCommand(CanExecute = nameof(CanChoose))]
    private void Open(ClueDoor door)
    {
        CanChoose = false;
        door.IsOpen = true;
        foreach (var candidate in Doors) candidate.ShowMatches = true;
        Prompt = door.IsSafe
            ? $"Gold! Door {door.Number} is the only star door in the middle."
            : door.OnEnd
                ? $"Bats! Door {door.Number} is on an end. Which star is in the middle?"
                : $"Bats! Door {door.Number} is in the middle, but it has a key. Which one has a star?";
        Hint = door.IsSafe ? "" : "Press R to try again, or Next to move on";
        Play(door.IsSafe ? Cue.Cheer : Cue.Oops);
    }

    public override void Reset()
    {
        FirstClue = SecondClue = CanChoose = false;
        foreach (var door in Doors) door.IsOpen = door.ShowMatches = false;
        Prompt = "One door hides gold. The others hide bats! Each guardian knows one clue.";
        Hint = "Ask the first guardian";
    }
}

public sealed partial class ClueDoor(int number, string symbol) : ObservableObject
{
    public int Number { get; } = number;
    public string Symbol { get; } = symbol;
    public bool OnEnd => Number is 1 or 4;
    public bool HasStar => Symbol == "star";
    public bool IsSafe => HasStar && !OnEnd;
    [ObservableProperty] public partial bool ShowMatches { get; set; }
    public string Prize => IsSafe ? "chest" : "bat";
    [ObservableProperty] public partial bool IsOpen { get; set; }
}
