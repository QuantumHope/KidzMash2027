using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Audio;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

public sealed partial class PotionsViewModel : RoomViewModel
{
    public const string Red = "l=#E82738 L=#FF7771 s=#9C1021 S=#FFCFAB";
    public const string Blue = "l=#2688EF L=#7BDFFF s=#193FAD S=#B7FAFF";

    private record Mission(string Goal, int FirstBlue, int SecondBlue);
    private static readonly Mission[] Missions =
    [
        new("Cross the lake! Blue potions let you breathe underwater.", 8, 18),
        new("Sneak past the dragon! Blue potions make you invisible.", 14, 10),
        new("Fly over the lava! Blue potions give you wings.", 10, 11)
    ];

    private readonly Random _random;
    private int _index;

    public PotionsViewModel(Random? random = null)
    {
        _random = random ?? Random.Shared;
        Reset();
    }

    [ObservableProperty] public partial IReadOnlyList<PotionBag> Bags { get; private set; } = [];
    [ObservableProperty] public partial string MissionText { get; private set; } = "";
    [ObservableProperty] public partial string Summary { get; private set; } = "";
    [ObservableProperty] public partial bool Revealed { get; private set; }
    [ObservableProperty] public partial bool ShowingCareers { get; private set; }

    private void StartMission(int index)
    {
        _index = index;
        var mission = Missions[index];
        MissionText = $"{index + 1} of {Missions.Length}   ·   {mission.Goal}";
        Bags = [
            new PotionBag(0, mission.FirstBlue, _random, Play),
            new PotionBag(1, mission.SecondBlue, _random, Play)
        ];
        Revealed = false;
        Summary = "";
        Hint = "Tap a bag to draw and put it back. Vote before you peek!";
    }

    [RelayCommand]
    private void Reveal()
    {
        if (Revealed || ShowingCareers) return;
        foreach (var bag in Bags) bag.Revealed = true;
        var ranked = Bags.OrderByDescending(b => b.BlueTotal).ToArray();
        int lead = ranked[0].BlueTotal - ranked[1].BlueTotal;
        Summary = $"{ranked[0].Name} wins!  It has {lead} more blue than {ranked[1].Name}.";
        Revealed = true;
        Hint = _index == Missions.Length - 1 ? "Next: Who uses samples?" : "Next: Try another mission!";
        Play(Cue.Idea);
    }

    public override bool Advance()
    {
        if (ShowingCareers) return false;
        if (Revealed)
        {
            if (_index + 1 < Missions.Length) StartMission(_index + 1);
            else
            {
                ShowingCareers = true;
                Hint = "What would you like to find out with a sample?";
            }
        }
        else
        {
            var pending = Bags.Where(b => b.BlueCount + b.RedCount < 8).ToArray();
            if (pending.Length == 0) Reveal();
            else
            {
                foreach (var bag in pending) bag.Sample();
                Play(Cue.Idea);
                if (Bags.All(b => b.BlueCount + b.RedCount >= 8))
                    Hint = "Vote now! Next shows what's inside both bags.";
            }
        }
        return true;
    }

    public override void Reset()
    {
        ShowingCareers = false;
        StartMission(0);
    }
}

public sealed partial class PotionBag : ObservableObject
{
    private const int Size = 20;
    private static readonly string[] Colors =
    [
        "h=#CFACFF m=#9352DB d=#562891",
        "h=#87F8DD m=#17AF9B d=#086464"
    ];
    private readonly Random _random;
    private readonly Action<Cue> _play;

    public PotionBag(int index, int blue, Random random, Action<Cue> play)
    {
        Name = $"Bag {index + 1}";
        Color = Colors[index];
        BlueTotal = blue;
        _random = random;
        _play = play;
        Contents = Enumerable.Range(0, Size)
            .Select(i => i < blue ? PotionsViewModel.Blue : PotionsViewModel.Red).ToArray();
    }

    public string Name { get; }
    public string Color { get; }
    public int BlueTotal { get; }
    public string[] Contents { get; }
    public string MarginText => (2 * BlueTotal - Size) switch
    {
        > 0 and var lead => $"Blue by {lead}!",
        < 0 and var lead => $"Red by {-lead}!",
        _ => "A tie!"
    };
    public double BlueWidth => 14 * BlueTotal;
    public string Answer => $"{BlueTotal} blue · {Size - BlueTotal} red";
    [ObservableProperty] public partial int BlueCount { get; private set; }
    [ObservableProperty] public partial int RedCount { get; private set; }
    [ObservableProperty] public partial bool Revealed { get; internal set; }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDraw))]
    [NotifyPropertyChangedFor(nameof(DrawLabel))]
    public partial string? LastColor { get; private set; }
    public bool HasDraw => LastColor != null;
    public string DrawLabel => LastColor switch
    {
        PotionsViewModel.Blue => "Blue! Draw again",
        PotionsViewModel.Red => "Red! Draw again",
        _ => "Draw one"
    };

    [RelayCommand]
    public void Draw()
    {
        if (Revealed) return;
        Sample();
        _play(LastColor == PotionsViewModel.Blue ? Cue.Cheer : Cue.Oops);
    }

    internal void Sample()
    {
        LastColor = Contents[_random.Next(Size)];
        if (LastColor == PotionsViewModel.Blue) BlueCount++;
        else RedCount++;
    }
}
