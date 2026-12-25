using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Audio;
using GorillasCave.Rooms;

namespace GorillasCave.Show;

public enum Pace { Short, Standard, Extended }

public sealed partial class ShowViewModel
{
    private readonly Stopwatch _clock = new();
    private bool _music;
    public Pace Speed { get; private set; }

    public void SetPace(Pace pace)
    {
        if (Current is WalkViewModel walk) walk.CancelRoute();
        Speed = pace;
        foreach (var room in Rooms) room.Pace = pace;
    }

    internal static Pace NextPace(Pace pace) =>
        pace switch { Pace.Standard => Pace.Extended, Pace.Extended => Pace.Short, _ => Pace.Standard };

    public void CyclePace()
    {
        SetPace(NextPace(Speed));
        Timing();
    }

    public string TimeCheck
    {
        get
        {
            int budget = Speed switch { Pace.Short => 30, Pace.Standard => 60, _ => 75 };
            var elapsed = _clock.Elapsed;
            var left = budget - (int)elapsed.TotalMinutes;
            return $"{Speed}  ·  {(int)elapsed.TotalMinutes}:{elapsed.Seconds:00} elapsed  ·  {Math.Abs(left)} min {(left < 0 ? "over" : "left")}";
        }
    }

    public void Timing() => ShowToast(TimeCheck);
    public void NoSecondScreen() => ShowToast("Presenter notes need a second display");

    public string PresenterNote => Crowd?.Line ?? Current switch
    {
        WalkViewModel walk => walk.Reply,
        RoomStageViewModel { Careers: { } camp } => camp.Question + " Invite a child to name another job.",
        RoomStageViewModel stage => stage.Room.Id switch
        {
            "potions" => "Ask for one or two fingers. Can a small sample fool us?",
            "doors" => "Click the first pick, then record stay or switch. What happens if we started with a rotten banana?",
            "liars" => "Which door fits every clue? In the fruit grid, only Zig can have the apple.",
            "machines" => "Ask for a clap when the robot should peel. Move Peel before Drop.",
            "blocks" => "Predict, run, edit, rerun. Try four moves, then ON target. Bonus round uses three jumps of two.",
            "morality" => "Shout STOP at the first mistake. Which rule would help? Keep the silly radio for extra time.",
            "bigask" => "Let the spiders in first. Which detail did we forget?",
            "golem" => "Ask who really needs the secret. Thumbs up or down for each request.",
            "treasure" => "B wins 11 to 7. Move two tiles twice. Reject the broccoli note.",
            _ => "Invite everyone to wake the gorilla and spot the dangers."
        },
        FinaleViewModel => "Lead the dance. Invite families to try the bag game or Scratch.",
        _ => "C starts a crowd game. P changes pace. V takes you straight to the vault."
    };

    public void JumpToVault()
    {
        int vault = Rooms.ToList().FindIndex(r => r is TreasureViewModel);
        IsHelpOpen = false;
        if (vault >= 0) JumpToRoom(vault);
        else GoTo(FinalePosition);
    }

    public void SetMusic(bool enabled)
    {
        _music = enabled;
        SelectScore();
    }

    public void ToggleMusic()
    {
        SetMusic(!_music);
        ShowToast(!_music ? "Music off" : Sound.Muted ? "Music on · sound muted" : "Music on");
    }

    private void SelectScore() => Sound.Score(!_music ? null : Current switch
    {
        WalkViewModel walk => walk.Chapter,
        RoomStageViewModel stage => stage.Room.Chapter,
        FinaleViewModel => Act.Victory,
        _ => Act.Party
    });

    [ObservableProperty] public partial CrowdCard? Crowd { get; private set; }
    private int _beat;
    private string[] _directions = [];

    public void CrowdMoment()
    {
        if (Crowd != null) { CloseCrowd(); return; }
        IsHelpOpen = false;
        _beat = 0;
        if (Current is RoomStageViewModel { Room: BlocksViewModel blocks }) blocks.Pause();
        if (Current is RoomStageViewModel { Room: TreasureViewModel vault }) vault.Robot.Pause();
        (string[] directions, string title) = Current switch
        {
            FinaleViewModel => (new[] { "Pat your knees twice!", "Reach up for the gold!", "Do your best gorilla dance!" }, "Victory dance"),
            RoomStageViewModel { Room: TreasureViewModel } => (new[] { "Hands up! Catch the bananas!", "Quick! Toss them back!" }, "Banana avalanche"),
            RoomStageViewModel { Room.Chapter: Act.Logic } => (new[] { "I’m a robot. Give me ONE instruction.", "Step, turn or clap? Tell me how many!", "Run it again. What would you change?" }, "Program the wizard"),
            RoomStageViewModel { Room.Chapter: Act.Mischief } => (new[] { "Only copy me if I say Gorilla says.", "Gorilla says touch your nose!", "Clap twice!", "Caught you! Who waited for the rule?" }, "Gorilla says"),
            RoomStageViewModel { Room.Chapter: Act.Chance } => (new[] { "Hands up! Catch the bananas!", "How many did you catch?" }, "Banana avalanche"),
            _ => (new[] { "On three, shout WAKE UP!", "One ... two ... THREE!", "I was just resting my eyes!" }, "Wake the gorilla")
        };
        _directions = directions;
        Crowd = new CrowdCard(this, title, _directions[0], 0);
    }

    public void CloseCrowd() => Crowd = null;

    private void AdvanceCrowd()
    {
        if (Crowd == null) return;
        if (++_beat >= _directions.Length) { CloseCrowd(); return; }
        Crowd = new CrowdCard(this, Crowd.Title, _directions[_beat], _beat);
        Sound.Play(_beat == _directions.Length - 1 ? Cue.Laugh : Cue.Blip);
    }
}

public sealed partial class CrowdCard(ShowViewModel show, string title, string line, int beat)
{
    public string Title => title;
    public string Line => line;
    public bool Sleeping => Title == "Wake the gorilla" && beat < 2;
    public bool Raining => Title == "Banana avalanche";
    [RelayCommand] private void Next() => show.Next();
    [RelayCommand] private void Return() => show.CloseCrowd();
}
