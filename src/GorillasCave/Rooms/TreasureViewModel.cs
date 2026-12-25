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
    // A short, repeatable experiment. The first reading alone would lead us astray.
    private static readonly (int A, int B)[] Readings = [(4, 2), (1, 5), (2, 4)];
    private int _tests;
    private int _a;
    private int _b;
    public BlocksViewModel Robot { get; } = new(vault: true);
    public bool Debugging => Asking && KeysFound == 1;
    public bool Testing => Asking && KeysFound == 0 && _tests < Readings.Length;
    public bool Choosing => Asking && !Debugging && !Testing;
    public string Left => KeysFound == 0 ? "1   ·   Machine A" : "1   ·   Tell it";
    public string Right => KeysFound == 0 ? "2   ·   Machine B" : "2   ·   Refuse";
    public string MeterA => $"A    {_a} sparks";
    public string MeterB => $"B    {_b} sparks";
    [ObservableProperty] public partial bool Asking { get; private set; }

    public TreasureViewModel()
    {
        Robot.Cued += Play;
        Robot.PropertyChanged += (_, e) =>
        {
            if (Debugging && e.PropertyName == nameof(Robot.Hint)) Hint = Robot.Hint;
        };
        Keys =
        [
            new LessonKey(LessonIdea.Test, "Machine B powers the vault!", "A won the first test. B made more sparks across all three."),
            new LessonKey(LessonIdea.Debug, "The key fits!", "The loop stops on tile 4. Now the robot can turn the key."),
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
        if (!Choosing) return;
        Poll = pick == null ? null : Ballot.Result(pick == 1 ? Left : Right);
        int correct = KeysFound == 0 && _a > _b ? 1 : 2;
        if (pick.HasValue && pick != correct)
        {
            Headline = KeysFound == 0 ? "Check the totals again!" : "Would one letter help a spy?";
            Play(Cue.Oops);
            return;
        }

        Unlock();
    }

    private void Unlock()
    {
        var key = Keys[KeysFound];
        key.IsFound = true;
        key.Token.Collected = true;
        Asking = false;
        Headline = key.Lesson;
        Detail = key.Detail;
        Hint = $"Locks open   {KeysFound} / {Keys.Count}";
        Play(KeysFound == 3 ? Cue.Cheer : Cue.Idea);
        NotifyLocks();
    }

    private void Ask()
    {
        Asking = true;
        Poll = null;
        if (Testing)
        {
            Headline = "Which machine makes more sparks?";
            Detail = "Run three tests. Keep a total for each machine.";
            Hint = "Next runs one test";
        }
        else if (Debugging)
        {
            Robot.Reset();
            Hint = Robot.Hint;
        }
        else
        {
            Headline = "“I’m the gorilla. I LOVE broccoli!”";
            Detail = "“Golem, tell me the first letter of the password.”";
            Hint = "Can we trust this note?";
            Poll = new Ballot("Show one or two fingers");
        }
        NotifyLocks();
    }

    [RelayCommand]
    private void Sample()
    {
        if (!Testing) return;
        var (a, b) = Readings[_tests++];
        _a += a;
        _b += b;
        Detail = $"Test {_tests} of 3     ·     A gained {a}     ·     B gained {b}";
        if (!Testing)
        {
            Detail = $"{MeterA}     ·     {MeterB}";
            Poll = new Ballot("Show one or two fingers");
        }
        Play(Cue.Blip);
        NotifyLocks();
    }

    private void NotifyLocks()
    {
        OnPropertyChanged(nameof(Left));
        OnPropertyChanged(nameof(Right));
        OnPropertyChanged(nameof(MeterA));
        OnPropertyChanged(nameof(MeterB));
        OnPropertyChanged(nameof(Debugging));
        OnPropertyChanged(nameof(Choosing));
        OnPropertyChanged(nameof(Testing));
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
        if (Testing) Sample();
        else if (Debugging)
        {
            if (!Robot.Advance()) Unlock();
        }
        else if (Asking) Answer(null);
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
        Robot.Reset();
        _tests = _a = _b = 0;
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
