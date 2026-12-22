using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Audio;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

public sealed partial class PotionsViewModel : RoomViewModel
{
    public const string Red = "l=#E82738 L=#FF7771 s=#9C1021 S=#FFCFAB";
    public const string Blue = "l=#2688EF L=#7BDFFF s=#193FAD S=#B7FAFF";

    public PotionsViewModel(Random? random = null)
    {
        random ??= Random.Shared;
        Chests = [
            new("Chest 1", 18, random, React),
            new("Chest 2", 6, random, React),
            new("Chest 3", 11, random, React)
        ];
        Reset();
    }

    public IReadOnlyList<PotionChest> Chests { get; }

    private void React(Cue cue)
    {
        if (Chests.All(c => c.Revealed))
            Hint = "Why was the last chest harder to guess?";
        Play(cue);
    }

    public override bool Advance()
    {
        var chest = Chests.FirstOrDefault(c => !c.Revealed);
        if (chest is null) return false;
        if (chest.BlueCount + chest.RedCount < 8) chest.Draw();
        else chest.Reveal();
        return true;
    }

    public override void Reset()
    {
        foreach (var chest in Chests) chest.Reset();
        Hint = "Tap a chest to draw. Vote before you peek!";
    }
}

public sealed partial class PotionChest : ObservableObject
{
    private const int Size = 20;
    private readonly Random _random;
    private readonly Action<Cue> _play;
    private readonly int _blue;

    public PotionChest(string name, int blue, Random random, Action<Cue> play)
    {
        Name = name;
        _blue = blue;
        _random = random;
        _play = play;
        Contents = Enumerable.Range(0, Size)
            .Select(i => i < blue ? PotionsViewModel.Blue : PotionsViewModel.Red).ToArray();
    }

    public string Name { get; }
    public string[] Contents { get; }
    public string MarginText => (2 * _blue - Size) switch
    {
        > 0 and var lead => $"Blue by {lead}!",
        < 0 and var lead => $"Red by {-lead}!",
        _ => "A tie!"
    };
    public double BlueWidth => 14 * _blue;
    public string Answer => $"{_blue} blue · {Size - _blue} red";
    [ObservableProperty] public partial int BlueCount { get; set; }
    [ObservableProperty] public partial int RedCount { get; set; }
    [ObservableProperty] public partial bool Revealed { get; set; }
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDraw))]
    [NotifyPropertyChangedFor(nameof(DrawLabel))]
    public partial string? LastColor { get; set; }
    public bool HasDraw => LastColor is not null;
    public string DrawLabel => LastColor switch
    {
        PotionsViewModel.Blue => "Blue!",
        PotionsViewModel.Red => "Red!",
        _ => "Draw one"
    };

    [RelayCommand]
    public void Draw()
    {
        if (Revealed) return;
        // Sample with replacement so every pull has the same odds.
        LastColor = Contents[_random.Next(Size)];
        bool blue = LastColor == PotionsViewModel.Blue;
        if (blue) BlueCount++;
        else RedCount++;
        _play(blue ? Cue.Cheer : Cue.Oops);
    }

    [RelayCommand]
    public void Reveal()
    {
        if (Revealed) return;
        Revealed = true;
        _play(Cue.Idea);
    }

    public void Reset()
    {
        BlueCount = RedCount = 0;
        LastColor = null;
        Revealed = false;
    }
}
