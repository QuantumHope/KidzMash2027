using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Audio;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

public sealed partial class LiarsViewModel : RoomViewModel
{
    private static readonly string[][] Clues =
    [
        ["The safe door has a star.", "No gold behind doors 1 or 4."],
        ["The safe door has a key.", "Its number is even.", "No gold behind doors 1 or 6."]
    ];

    private int round;
    private int revealed;
    private bool opened;
    public LiarsViewModel() => Reset();

    [ObservableProperty] public partial IReadOnlyList<ClueDoor> Doors { get; set; } = [];
    [ObservableProperty] public partial string Prompt { get; set; } = "";
    [ObservableProperty] public partial string ClueText { get; set; } = "";
    [ObservableProperty] public partial string ActionText { get; set; } = "";
    [ObservableProperty] public partial bool Mystery { get; set; }
    [ObservableProperty] public partial bool Solved { get; set; }
    [ObservableProperty] public partial bool ShowAction { get; set; }
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenCommand))]
    public partial bool CanChoose { get; set; }

    private readonly MonkeyCase[] cases = MonkeyCase.CreateCases();
    [ObservableProperty] public partial MonkeyCase Case { get; private set; } = null!;

    public override bool Advance()
    {
        if (Mystery)
        {
            if (!Solved) Solve();
            else if (Pace == Pace.Extended && round + 1 < Clues.Length + cases.Length) StartRound(round + 1);
            else return false;
        }
        else if (opened) StartRound(Pace == Pace.Short ? Clues.Length : round + 1);
        else if (CanChoose) RevealDoor(Doors.Single(d => d.IsSafe));
        else
        {
            revealed++;
            ClueText = string.Join("    /    ", Clues[round].Take(revealed));
            CanChoose = revealed == Clues[round].Length;
            if (CanChoose) Poll = new Ballot("Point to a door");
            ShowAction = !CanChoose;
            ActionText = $"Get clue {revealed + 1}";
            Prompt = CanChoose ? "Which door fits every clue? How do you know?" : "Which doors can we rule out now?";
            Hint = CanChoose ? "Click a door to open it" : "Click above a door to cross it out or undo";
            Play(CanChoose ? Cue.Idea : Cue.Blip);
        }
        return true;
    }

    [RelayCommand]
    private void NextPuzzle() => Advance();

    [RelayCommand(CanExecute = nameof(CanChoose))]
    private void Open(ClueDoor door)
    {
        if (!CanChoose) return;
        RevealDoor(door, Ballot.Result($"Door {door.Number}"));
    }

    private void RevealDoor(ClueDoor door, Ballot? result = null)
    {
        Poll = result;
        opened = true;
        CanChoose = false;
        door.Crossed = false;
        door.IsOpen = true;
        foreach (var candidate in Doors) candidate.ShowMatches = true;
        Prompt = door.IsSafe
            ? round == 0 ? "Gold! Only door 3 has a star in the middle." : "Gold! Door 4 is even, has a key and is away from the ends."
            : $"Bats! Door {door.Number} {door.Reason}.";
        Hint = "Press R to replay Two Guardians";
        ActionText = round == 0 && Pace != Pace.Short ? "Try six doors" : "Banana mystery";
        ShowAction = true;
        Play(door.IsSafe ? Cue.Cheer : Cue.Oops);
    }

    [RelayCommand]
    private void CheckCase()
    {
        if (!Mystery || Solved) return;
        if (Case.Cells.All(c => c.Match == (c.Mark == GridCell.Yes)))
        {
            Solve();
            return;
        }

        Hint = Case.Cells.Any(c => c.Match && c.Mark == "X" || !c.Match && c.Mark == GridCell.Yes)
            ? "Check your marks against the clues"
            : "One check per row and column";
        Play(Cue.Oops);
    }

    private void Solve()
    {
        Solved = true;
        foreach (var cell in Case.Cells) cell.Mark = cell.Match ? GridCell.Yes : "X";
        Prompt = Case.Answer;
        Hint = Case.Hint;
        Play(Cue.Cheer);
    }

    public override void Reset() => StartRound(0);

    private void StartRound(int index)
    {
        Poll = null;
        round = index;
        revealed = 0;
        opened = CanChoose = Solved = false;
        Mystery = index >= Clues.Length;
        Case = cases[Mystery ? index - Clues.Length : 0];
        foreach (var door in Doors) door.IsOpen = door.Crossed = door.ShowMatches = false;
        foreach (var cell in Case.Cells) cell.Mark = Mystery ? cell.InitialMark : "";
        if (Mystery)
        {
            Prompt = Case.Question;
            Hint = "Clues filled in! Click for X, check, then blank";
            return;
        }

        string[] symbols = index == 0 ? ["star", "key", "star", "key"] : ["key", "star", "key", "key", "star", "key"];
        Doors = symbols.Select((symbol, i) => new ClueDoor(i + 1, symbol, symbols.Length)).ToArray();
        Prompt = index == 0 ? "One door hides gold. The others hide bats!" : "Six doors, three clues, one pile of gold!";
        ClueText = "";
        ActionText = "Get clue 1";
        ShowAction = true;
        Hint = "Click above a door to cross it out or undo";
    }
}

public sealed partial class ClueDoor(int number, string symbol, int count) : ObservableObject
{
    public int Number { get; } = number;
    public string Symbol { get; } = symbol;
    [ObservableProperty] public partial bool ShowMatches { get; set; }
    public bool HasStar => Symbol == "star";
    public string Matches => count == 4
        ? $"{(HasStar ? "★" : "–")}   {(!OnEnd ? "Middle" : "–")}"
        : $"{(!HasStar ? "Key" : "–")}   {(Number % 2 == 0 ? "Even" : "–")}   {(!OnEnd ? "Inner" : "–")}";
    public bool OnEnd => Number == 1 || Number == count;
    public string? Reason => (count, Symbol) switch
    {
        _ when OnEnd => "is on an end",
        (4, "key") => "has a key",
        (6, "star") => "has a star",
        (6, _) when Number % 2 != 0 => "has an odd number",
        _ => null
    };
    public bool IsSafe => Reason == null;
    public string Prize => IsSafe ? "chest" : "bat";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(MarkLabel))] public partial bool IsOpen { get; set; }
    public string MarkLabel => IsOpen ? "Opened" : Crossed ? "Undo" : "Cross out";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(MarkLabel))] public partial bool Crossed { get; set; }

    [RelayCommand]
    private void Toggle()
    {
        if (!IsOpen) Crossed = !Crossed;
    }
}
