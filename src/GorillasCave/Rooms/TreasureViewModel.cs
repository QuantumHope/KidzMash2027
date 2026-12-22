using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Audio;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

/// <summary>
/// Treasure Room: the ending. The Golden Banana is locked in a chest with three locks,
/// and each key is one big idea from the talk. Beats: the locked chest, three keys, then the chest opens.
/// </summary>
public sealed partial class TreasureViewModel : RoomViewModel
{
    public TreasureViewModel()
    {
        Keys =
        [
            new LessonKey(LessonIdea.Debug, "Hunt bugs", "Real programmers hunt bugs.",
                "We moved the peeling step before the banana went on the bread."),
            new LessonKey(LessonIdea.Test, "Test it", "Scientists test to settle arguments.",
                "We didn't just argue about potions and doors. We tested them, lots of times."),
            new LessonKey(LessonIdea.Safety, "Ask clearly", "Tell an AI what you want, AND what you don't.",
                "Go on green. Never drive through a busy crossing."),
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

    public string ButtonText => KeysFound < Keys.Count ? "Find a key" : "Open the chest!";

    public bool ShowButton => !IsOpen;

    public override bool Advance()
    {
        if (IsOpen) return false;
        Step();
        return true;
    }

    [RelayCommand]
    private void Step()
    {
        var next = Keys.FirstOrDefault(k => !k.IsFound);
        if (next is not null)
        {
            next.IsFound = true;
            Headline = next.Lesson;
            Detail = next.Detail;
            Hint = KeysFound < Keys.Count ? "Press Next for the next key" : "Press Next to open the chest";
            Play(Cue.Idea);
        }
        else if (!IsOpen)
        {
            IsOpen = true;
            Headline = "The Golden Banana is ours!";
            Detail = "Luck, logic and big brains. You outwitted the whole cave!";
            Hint = "";
            Play(Cue.Treasure);
        }
        OnPropertyChanged(nameof(KeysFound));
        OnPropertyChanged(nameof(ButtonText));
    }

    public override void Reset()
    {
        foreach (var k in Keys) k.IsFound = false;
        IsOpen = false;
        Headline = "The treasure room!";
        Detail = "Three big ideas unlock the Golden Banana. Can you remember them?";
        Hint = "Press Next to find the first key";
        OnPropertyChanged(nameof(KeysFound));
        OnPropertyChanged(nameof(ButtonText));
    }
}

public enum LessonIdea { Debug, Test, Safety }

/// <summary>One of the three keys: a short label under the key, and the full idea once it's found.</summary>
public sealed partial class LessonKey(LessonIdea idea, string label, string lesson, string detail) : ObservableObject
{
    public LessonIdea Idea { get; } = idea;
    public string Label { get; } = label;
    public string Lesson { get; } = lesson;
    public string Detail { get; } = detail;

    [ObservableProperty] public partial bool IsFound { get; set; }
}
