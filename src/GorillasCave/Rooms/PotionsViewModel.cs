using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Audio;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

/// <summary>
/// Poison Potions: three bottles that differ only by the color of the stones in them.
/// Orange-stone potions are poison 9 times in 10, blue-stone potions only 1 time in 10.
/// Beats: ask the room, (someone picks), test ten of each, then the lesson.
/// </summary>
public sealed partial class PotionsViewModel : RoomViewModel
{
    public const string Orange = "s=#E8833A S=#FFC08A";
    public const string Blue = "s=#3E7CC8 S=#8FC0FF";

    private DispatcherTimer? _timer;

    public PotionsViewModel()
    {
        Bottles =
        [
            new PotionBottle("A", Orange, false),
            new PotionBottle("B", Blue, true),
            new PotionBottle("C", Orange, false),
        ];
        Reset();
    }

    public ObservableCollection<PotionBottle> Bottles { get; }

    public ObservableCollection<TestVial> OrangeRow { get; } = [];
    public ObservableCollection<TestVial> BlueRow { get; } = [];

    [ObservableProperty] public partial string Headline { get; set; } = "";
    [ObservableProperty] public partial string Detail { get; set; } = "";
    [ObservableProperty] public partial bool IsTesting { get; set; }
    [ObservableProperty] public partial bool ShowMoral { get; set; }
    [ObservableProperty] public partial bool HasPicked { get; set; }
    [ObservableProperty] public partial int OrangePoison { get; set; }
    [ObservableProperty] public partial int BluePoison { get; set; }

    public bool ShowBottles => !IsTesting;

    partial void OnIsTestingChanged(bool value) => OnPropertyChanged(nameof(ShowBottles));

    public override bool Advance()
    {
        if (_timer is { IsEnabled: true })
        {
            FinishTest();
            return true;
        }
        if (!IsTesting)
        {
            StartTest();
            return true;
        }
        if (!ShowMoral)
        {
            ShowMoral = true;
            Headline = "Smart, not certain!";
            Detail = "Blue is MUCH safer, but not perfectly safe. Scientists call this probability.";
            Hint = "";
            Play(Cue.Idea);
            return true;
        }
        return false;
    }

    [RelayCommand]
    private void Drink(PotionBottle bottle)
    {
        foreach (var b in Bottles) b.IsPicked = b == bottle;
        HasPicked = true;
        if (bottle.IsSafest)
        {
            Headline = $"{bottle.Letter}! Probably safe.";
            Detail = "Blue stones are poison only 1 time in 10. Smart, not certain!";
            Play(Cue.Cheer);
        }
        else
        {
            Headline = $"{bottle.Letter}? Yikes, risky!";
            Detail = "Orange stones are poison 9 times in 10. Guess again?";
            Play(Cue.Oops);
        }
        Hint = "Press Next to test ten of each";
    }

    [RelayCommand]
    private void Test() => StartTest();

    private void StartTest()
    {
        IsTesting = true;
        Headline = "Let's test ten of each!";
        Detail = "Watch the skulls pile up.";
        Hint = "";
        OrangeRow.Clear();
        BlueRow.Clear();
        // Exactly 9 of 10 orange are poison and 1 of 10 blue, so the picture matches the numbers.
        for (int i = 0; i < 10; i++)
        {
            OrangeRow.Add(new TestVial(Orange, i != 6));
            BlueRow.Add(new TestVial(Blue, i == 3));
        }
        OrangePoison = BluePoison = 0;

        int revealed = 0;
        _timer?.Stop();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(260) };
        _timer.Tick += (_, _) =>
        {
            if (revealed >= 10)
            {
                FinishTest();
                return;
            }
            Reveal(revealed++);
            Play(Cue.Blip);
        };
        _timer.Start();
    }

    private void Reveal(int i)
    {
        OrangeRow[i].IsRevealed = true;
        BlueRow[i].IsRevealed = true;
        OrangePoison = OrangeRow.Count(v => v.IsRevealed && v.IsPoison);
        BluePoison = BlueRow.Count(v => v.IsRevealed && v.IsPoison);
    }

    private void FinishTest()
    {
        _timer?.Stop();
        for (int i = 0; i < OrangeRow.Count; i++) Reveal(i);
        Headline = "Orange: 9 poison. Blue: just 1.";
        Detail = "Same bottles, different stones, very different odds.";
        Play(Cue.Rumble);
        Hint = "Press Next for the big idea";
    }

    public override void Reset()
    {
        _timer?.Stop();
        foreach (var b in Bottles) b.IsPicked = false;
        OrangeRow.Clear();
        BlueRow.Clear();
        IsTesting = false;
        ShowMoral = false;
        HasPicked = false;
        Headline = "Which potion is safest to drink?";
        Detail = "Shout A, B or C. Only the stones are different.";
        Hint = "Click a potion to drink it";
    }
}

public sealed partial class PotionBottle(string letter, string recolor, bool isSafest) : ObservableObject
{
    public string Letter { get; } = letter;
    public string Recolor { get; } = recolor;
    public bool IsSafest { get; } = isSafest;

    [ObservableProperty] public partial bool IsPicked { get; set; }
}

public sealed partial class TestVial(string recolor, bool isPoison) : ObservableObject
{
    public string Recolor { get; } = recolor;
    public bool IsPoison { get; } = isPoison;
    public string Icon => IsPoison ? "skull" : "check";

    [ObservableProperty] public partial bool IsRevealed { get; set; }
}
