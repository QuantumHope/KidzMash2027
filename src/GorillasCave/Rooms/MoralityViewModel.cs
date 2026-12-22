using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Audio;
using GorillasCave.Rooms.Logic;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

public record RuleBlock(DrivingRule Rule, string Text, string Color);

public sealed partial class MoralityViewModel : RoomViewModel
{
    private static readonly RuleBlock[] Blocks =
    [
        new(DrivingRule.Red, "Red light → stop, wait for green", "#BE3954"),
        new(DrivingRule.Stop, "STOP sign → full stop", "#AC521D"),
        new(DrivingRule.Clear, "Crossing busy → wait until clear", "#087463"),
        new(DrivingRule.Right, "Right on red → if allowed & clear", "#6550BC")
    ];

    public MoralityViewModel() => Reset();
    public ObservableCollection<RuleBlock> Available { get; } = [];
    public ObservableCollection<RuleBlock> Rules { get; } = [];
    [ObservableProperty] public partial CityDrive Drive { get; set; } = new(DrivingRule.None);
    [ObservableProperty] public partial bool Running { get; set; }
    [ObservableProperty] public partial bool CanVote { get; set; }
    [ObservableProperty] public partial string Prompt { get; set; } = "";
    [ObservableProperty] public partial int Okay { get; set; }
    [ObservableProperty] public partial int NotOkay { get; set; }
    private bool _showMoral;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(RulesButtonText))]
    public partial bool RulesVisible { get; set; }
    public string RulesButtonText => RulesVisible ? "Hide rules" : "Show rules";

    [RelayCommand]
    private void ToggleRules()
    {
        RulesVisible = !RulesVisible;
        if (!Running && !Drive.Arrived) SetEditorHint();
    }

    private void SetEditorHint() => Hint = RulesVisible
        ? "Drag or tap a block to add or remove it"
        : "Run the robot or show rules to edit its program";

    public void Toggle(RuleBlock block)
    {
        if (Running) return;
        if (Available.Remove(block)) Rules.Add(block);
        else if (Rules.Remove(block)) Available.Add(block);
        Prepare();
        Play(Cue.Blip);
    }

    private void Prepare()
    {
        Drive = new(Rules.Aggregate(DrivingRule.None, (flags, b) => flags | b.Rule));
        CanVote = _showMoral = false;
        Okay = NotOkay = 0;
        Prompt = Rules.Count == 0 ? "Can our robot get to school without squashing a banana?"
            : "Try the new rules. Watch both lights and the STOP sign!";
        SetEditorHint();
    }

    [RelayCommand]
    private void RunRobot()
    {
        if (Running) return;
        Prepare();
        Running = true;
        Prompt = Drive.Message;
        Hint = "Watch the crossings • Next skips to the result";
        Play(Cue.Blip);
    }

    public void Tick()
    {
        if (!Running) return;
        Drive.Step();
        Prompt = Drive.Message;
        if (Drive.Violation) Play(Cue.Siren);
        if (Drive.Arrived) Finish();
    }

    private void Finish(bool skippedViolation = false)
    {
        Running = false;
        CanVote = true;
        int flat = Drive.Bananas.Count(b => b.Flat);
        Prompt = Drive.RanRed ? $"Ran a red light! Bananas flattened: {flat}. What rule would help?"
            : Drive.MissedStop ? $"Missed the STOP rule! Bananas flattened: {flat}."
            : flat > 0 ? $"Squashed {flat}! How can we protect bananas in the road?"
            : Drive.TurnedOnRed ? "Safe at school! We stopped, checked and turned on red."
            : "Safe at school! Could we turn sooner at the second light?";
        Hint = Available.Count > 0 ? "Vote, then edit the rules or press Next" : "Vote, then press Next for the big idea";
        Play(Drive.Safe ? Cue.Cheer : skippedViolation ? Cue.Siren : Cue.Oops);
    }

    [RelayCommand] private void VoteOkay() => Okay++;
    [RelayCommand] private void VoteNotOkay() => NotOkay++;

    public override bool Advance()
    {
        if (Running)
        {
            // Play at most one siren for the part of the drive the presenter skips.
            bool violation = false;
            while (!Drive.Arrived)
            {
                Drive.Step();
                violation |= Drive.Violation;
            }
            Finish(violation);
        }
        else if (!Drive.Arrived) RunRobot();
        else if (Available.Count > 0) Toggle(Blocks.First(Available.Contains));
        else if (!_showMoral)
        {
            _showMoral = true;
            Prompt = "Even when a turn is allowed, who needs to cross safely first?";
            Hint = "";
            Play(Cue.Idea);
        }
        else return false;
        return true;
    }

    public override void Reset()
    {
        Running = false;
        RulesVisible = false;
        Rules.Clear();
        Available.Clear();
        foreach (var block in Blocks) Available.Add(block);
        Prepare();
    }
}
