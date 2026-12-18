using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Audio;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

/// <summary>
/// Right and Wrong: a helper robot follows its rules exactly. Each time it does something not-okay,
/// the room votes and we add a rule. Three versions, then the lesson.
/// </summary>
public sealed partial class MoralityViewModel : RoomViewModel
{
    public static IReadOnlyList<(string Rule, string Outcome)> Versions { get; } =
    [
        ("Get the gorilla a banana as FAST as you can.",
         "ZOOM! The robot grabbed the banana right out of a little bat's hands."),
        ("Don't take things that belong to someone else.",
         "The robot found a banana across the spider pit and ran over the wobbly bridge. It almost fell in!"),
        ("Keep everyone safe, including yourself.",
         "The robot wasn't sure what to do... so it asked the gorilla for help. Good robot!"),
    ];

    public MoralityViewModel() => Reset();

    public ObservableCollection<RuleLine> Rules { get; } = [];

    [ObservableProperty] public partial int Version { get; set; }
    [ObservableProperty] public partial bool HasRun { get; set; }
    [ObservableProperty] public partial string Prompt { get; set; } = "";
    [ObservableProperty] public partial string? RobotSays { get; set; }
    [ObservableProperty] public partial int Okay { get; set; }
    [ObservableProperty] public partial int NotOkay { get; set; }
    [ObservableProperty] public partial bool ShowMoral { get; set; }

    public bool SceneBat => Version == 0;
    public bool ScenePit => Version > 0;
    public bool BatHasBanana => Version == 0 && !HasRun;
    public bool RobotHasBanana => Version == 0 && HasRun;
    public bool BananaAcrossPit => Version > 0;
    public bool GorillaHelps => Version == 2 && HasRun;
    public bool HasRobotSays => RobotSays is not null;

    /// <summary>Where the robot stands: it starts on the left and moves toward the banana when it runs.</summary>
    public double RobotX => !HasRun ? 660 : Version switch { 0 => 880, 1 => 900, _ => 760 };
    public double RobotY => HasRun && Version == 1 ? 420 : 428;
    public bool SceneBridge => Version == 1;
    public bool SceneAsk => Version == 2;
    public bool CanVote => HasRun && Version < Versions.Count - 1;
    public bool CanRun => !HasRun;
    public bool CanAddRule => HasRun && Version < Versions.Count - 1;
    public string OkayText => $"OKAY  {Okay}";
    public string NotOkayText => $"NOT OKAY  {NotOkay}";

    partial void OnVersionChanged(int value) => Refresh();
    partial void OnHasRunChanged(bool value) => Refresh();
    partial void OnRobotSaysChanged(string? value) => OnPropertyChanged(nameof(HasRobotSays));
    partial void OnOkayChanged(int value) => OnPropertyChanged(nameof(OkayText));
    partial void OnNotOkayChanged(int value) => OnPropertyChanged(nameof(NotOkayText));

    private void Refresh()
    {
        foreach (var name in new[] { nameof(SceneBat), nameof(SceneBridge), nameof(SceneAsk), nameof(ScenePit), nameof(BatHasBanana), nameof(RobotHasBanana),
                     nameof(BananaAcrossPit), nameof(GorillaHelps), nameof(RobotX), nameof(RobotY), nameof(CanVote), nameof(CanRun), nameof(CanAddRule) })
            OnPropertyChanged(name);
    }

    public override bool Advance()
    {
        if (!HasRun) RunRobot();
        else if (Version < Versions.Count - 1) AddRule();
        else if (!ShowMoral)
        {
            ShowMoral = true;
            Prompt = "Machines don't know right from wrong. People have to explain it to them, very carefully.";
            Hint = "";
            Play(Cue.Idea);
        }
        else return false;
        return true;
    }

    [RelayCommand]
    private void RunRobot()
    {
        HasRun = true;
        Prompt = Versions[Version].Outcome;
        RobotSays = Version switch
        {
            0 => "MISSION COMPLETE.",
            1 => "WOBBLE WOBBLE.",
            _ => "Can you help me?",
        };
        Hint = Version < Versions.Count - 1 ? "Was that okay? Vote, then add a rule" : "Press Next for the big idea";
        Play(Version < Versions.Count - 1 ? Cue.Oops : Cue.Cheer);
    }

    [RelayCommand]
    private void VoteOkay() => Okay++;

    [RelayCommand]
    private void VoteNotOkay() => NotOkay++;

    [RelayCommand]
    private void AddRule()
    {
        if (Version >= Versions.Count - 1) return;
        foreach (var r in Rules) r.IsNew = false;
        Version++;
        Rules.Add(new RuleLine(Rules.Count + 1, Versions[Version].Rule) { IsNew = true });
        HasRun = false;
        RobotSays = null;
        Okay = NotOkay = 0;
        Prompt = "New rule added. Let's try again!";
        Play(Cue.Blip);
        Hint = "Click Run the robot";
    }

    public override void Reset()
    {
        Rules.Clear();
        Rules.Add(new RuleLine(1, Versions[0].Rule) { IsNew = true });
        Version = 0;
        HasRun = false;
        ShowMoral = false;
        RobotSays = null;
        Okay = NotOkay = 0;
        Prompt = "This robot follows its rules EXACTLY. Here's its rule:";
        Hint = "Click Run the robot";
        Refresh();
    }
}

public sealed partial class RuleLine(int number, string text) : ObservableObject
{
    public string Text { get; } = $"{number}. {text}";

    [ObservableProperty] public partial bool IsNew { get; set; }
}
