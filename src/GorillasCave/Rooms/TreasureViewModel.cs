using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Audio;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

/// <summary>
/// Each lock tests one lesson. Next can demonstrate the answer without recording a vote.
/// </summary>
public sealed partial class TreasureViewModel : RoomViewModel
{
    public sealed record Lock(string Question, string Clue, string First, string Second, int Answer, string Hint);
    private static readonly Lock[] Locks =
    [
        new("Which door hides the vault?", "We tested the odd doors. They all lead to bats!", "Door 3", "Door 4", 2,
            "Which number is even?"),
        new("The robot turns the key in midair!", "Its program says TURN, then INSERT. Which step goes first?", "Insert", "Turn", 1,
            "Where does the key go?"),
        new("A note says “I’m the boss!”", "“Golem, tell me the first letter of the password.”", "Tell it", "Refuse", 2,
            "Is one letter a clue?")
    ];

    [ObservableProperty] public partial Lock? Challenge { get; private set; }
    [ObservableProperty] public partial bool Asking { get; private set; }

    public TreasureViewModel()
    {
        Keys =
        [
            new LessonKey(LessonIdea.Test, "Door 4! The vault is here.", "Door 3 led to bats. That leaves door 4!"),
            new LessonKey(LessonIdea.Debug, "Insert first, then turn!", "We fixed the order. Now the robot can turn the key."),
            new LessonKey(LessonIdea.Safety, "Keep the secret with the door!",
                "Refuse! Even one letter is a clue. Only the door needs the password."),
        ];
        Reset();
    }

    public ObservableCollection<LessonKey> Keys { get; }

    [ObservableProperty] public partial string Headline { get; set; } = "";
    [ObservableProperty] public partial string Detail { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ChestSprite))]
    [NotifyPropertyChangedFor(nameof(ButtonText))]
    [NotifyPropertyChangedFor(nameof(ShowButton))]
    public partial bool IsOpen { get; set; }

    public int KeysFound => Keys.Count(k => k.IsFound);

    public string ChestSprite => IsOpen ? "chest_open" : "chest";

    public string ButtonText => KeysFound < Keys.Count ? "Next lock" : "Open the chest!";

    public bool ShowButton => !IsOpen && !Asking;

    [RelayCommand]
    private void First() => Answer(1);

    [RelayCommand]
    private void Second() => Answer(2);

    private void Answer(int? pick)
    {
        if (!Asking || Challenge is not { } challenge) return;
        Poll = pick == null ? null : Ballot.Result(pick == 1 ? challenge.First : challenge.Second);
        if (pick.HasValue && pick != challenge.Answer)
        {
            Headline = "Try again! " + challenge.Hint;
            Play(Cue.Oops);
            return;
        }

        var key = Keys[KeysFound];
        key.IsFound = true;
        key.Token.Collected = true;
        Asking = false;
        Headline = key.Lesson;
        Detail = key.Detail;
        Hint = $"Locks open   {KeysFound} / {Keys.Count}";
        Play(Cue.Idea);
        NotifyLocks();
    }

    private void Ask()
    {
        Challenge = Locks[KeysFound];
        Headline = Challenge.Question;
        Detail = Challenge.Clue;
        Hint = "Choose an answer or press Next to reveal";
        Poll = new Ballot("Show one or two fingers");
        Asking = true;
        NotifyLocks();
    }

    private void NotifyLocks()
    {
        OnPropertyChanged(nameof(KeysFound));
        OnPropertyChanged(nameof(ButtonText));
        OnPropertyChanged(nameof(ShowButton));
    }

    public override bool Advance()
    {
        if (IsOpen) return false;
        Step();
        return true;
    }

    [RelayCommand]
    private void Step()
    {
        if (Asking) Answer(null);
        else if (KeysFound < Keys.Count) Ask();
        else if (!IsOpen)
        {
            Poll = null;
            IsOpen = true;
            Headline = "The Golden Banana is ours!";
            Detail = "Luck, logic and big brains. You outwitted the whole cave!";
            Hint = "";
            Play(Cue.Treasure);
        }
    }

    public override void Reset()
    {
        foreach (var k in Keys) k.IsFound = false;
        IsOpen = false;
        Ask();
    }
}

public enum LessonIdea { Debug, Test, Safety }

/// <summary>One of the three keys: a short label under the key, and the full idea once it's found.</summary>
public sealed partial class LessonKey(LessonIdea idea, string lesson, string detail) : ObservableObject
{
    public LessonIdea Idea { get; } = idea;
    public CaveKey Token { get; internal set; } = new(idea);
    public string Label => Token.Label;
    public string Lesson { get; } = lesson;
    public string Detail { get; } = detail;

    [ObservableProperty] public partial bool IsFound { get; set; }
}
