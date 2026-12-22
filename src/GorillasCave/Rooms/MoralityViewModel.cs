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
        Hint = "Drag or tap a block to add or remove it";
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
        if (Prompt != Drive.Message)
        {
            Prompt = Drive.Message;
            if (Drive.HitBanana) Play(Cue.Oops);
        }
        if (!Drive.Arrived) return;
        Running = false;
        CanVote = true;
        int flat = Drive.Bananas.Count(b => b.Flat);
        Prompt = Drive.RanRed ? $"Ran a red light! Bananas flattened: {flat}. What rule would help?"
            : Drive.MissedStop ? $"Missed the STOP rule! Bananas flattened: {flat}."
            : flat > 0 ? $"Squashed {flat}! How can we protect bananas in the road?"
            : Drive.TurnedOnRed ? "Safe at school! We stopped, checked and turned on red."
            : "Safe at school! Could we turn sooner at the second light?";
        Hint = Available.Count > 0 ? "Vote, then edit the rules or press Next" : "Vote, then press Next for the big idea";
        Play(Drive.Safe ? Cue.Cheer : Cue.Oops);
    }

    [RelayCommand] private void VoteOkay() => Okay++;
    [RelayCommand] private void VoteNotOkay() => NotOkay++;

    public override bool Advance()
    {
        if (Running) { while (Running) Tick(); }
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
        Rules.Clear();
        Available.Clear();
        foreach (var block in Blocks) Available.Add(block);
        Prepare();
    }
}
