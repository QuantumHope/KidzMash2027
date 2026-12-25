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
        new(DrivingRule.Red, "Red → wait for green", "#BE3954"),
        new(DrivingRule.Stop, "STOP sign → full stop", "#AC521D"),
        new(DrivingRule.Clear, "Busy crossing → wait", "#087463"),
        new(DrivingRule.Right, "Right on red → if safe & legal", "#6550BC"),
        new(DrivingRule.OneWay, "Obey one-way streets", "#265D98"),
        new(DrivingRule.Barriers, "Avoid barriers", "#A63F20"),
        new(DrivingRule.SpeedOnYellow, "Yellow light → speed up", "#966000"),
        new(DrivingRule.Music, "Driving → play silly music", "#99407E")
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
    private int _radioTicks;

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

    private void Prepare(bool starting = false)
    {
        Drive = new(Rules.Aggregate(DrivingRule.None, (flags, b) => flags | b.Rule));
        if (starting) ClosePoll();
        else Poll = new Ballot("Safe trip?", "Thumbs up", "Thumbs down");
        CanVote = _showMoral = false;
        Okay = NotOkay = 0;
        Prompt = Rules.Count == 0 ? "Can our robot get to school without squashing a banana?"
            : Rules.Any(b => b.Rule == DrivingRule.SpeedOnYellow) ? "Should the robot speed up when a light turns yellow?"
            : Drive.MusicEnabled ? "Can the robot play silly music and still follow the rules?"
            : "Try the new rules. Watch the lights, signs and barriers!";
        SetEditorHint();
    }

    [RelayCommand]
    private void RunRobot()
    {
        if (Running) return;
        Prepare(starting: true);
        Running = true;
        _radioTicks = 0;
        Prompt = Drive.Message;
        Hint = "Watch the crossings • Next skips to the result";
        Play(Cue.Blip);
    }

    public void Tick()
    {
        if (!Running) return;
        Drive.Step();
        Prompt = Drive.Message;
        if (Drive.Violation) Play(Warning);
        else if (!Drive.Arrived && Drive.MusicEnabled && _radioTicks++ % 67 == 0) Play(Cue.CarRadio);
        if (Drive.Arrived) Finish();
    }

    private Cue Warning => Drive.HitBarrier ? Cue.Crash : Drive.WentWrongWay ? Cue.WrongWay : Cue.Siren;

    private void Finish(bool skippedViolation = false)
    {
        Running = false;
        CanVote = true;
        int flat = Drive.Bananas.Count(b => b.Flat);
        Prompt = Drive.RanRed ? $"Ran a red light! Bananas flattened: {flat}. What rule would help?"
            : Drive.MissedStop ? $"Missed the STOP rule! Bananas flattened: {flat}."
            : flat > 0 ? $"Squashed {flat}! How can we protect bananas in the road?"
            : Drive.WentWrongWay ? "Wrong way! Which rule makes the car follow the arrow?"
            : Drive.HitBarrier ? "Crash! Which rule keeps the car out of the roadwork?"
            : Drive.SpedOnYellow ? "We sped up on yellow! Which rule should we remove?"
            : Drive.MusicEnabled ? "Safe at school! Did the silly music change how we drove?"
            : Drive.TurnedOnRed ? "Safe at school! We stopped, checked and turned on red."
            : "Safe at school! Could we turn sooner at the second light?";
        Hint = Drive.SpedOnYellow || NextBlock != null
            ? "Vote, then edit the rules or press Next" : "Vote, then press Next for the big idea";
        Play(Drive.Safe ? Cue.Cheer : skippedViolation ? Warning : Cue.Oops);
    }

    [RelayCommand] private void VoteOkay() => Okay++;
    [RelayCommand] private void VoteNotOkay() => NotOkay++;

    private RuleBlock? NextBlock => Blocks.FirstOrDefault(b =>
        Available.Contains(b) && (b.Rule != DrivingRule.SpeedOnYellow || !Drive.MusicEnabled));

    public override bool Advance()
    {
        if (Running)
        {
            // Play at most one warning for the part of the drive the presenter skips.
            bool violation = false;
            while (!Drive.Arrived)
            {
                Drive.Step();
                violation |= Drive.Violation;
            }
            Finish(violation);
        }
        else if (!Drive.Arrived) RunRobot();
        else if (Drive.SpedOnYellow)
        {
            // The clicker tries the risky rule once, then replaces it with music.
            Toggle(Rules.Single(b => b.Rule == DrivingRule.SpeedOnYellow));
            if (Available.FirstOrDefault(b => b.Rule == DrivingRule.Music) is { } music) Toggle(music);
        }
        else if ((!Drive.Safe || Pace == Pace.Extended) && NextBlock is { } missing) Toggle(missing);
        else if (!_showMoral)
        {
            _showMoral = true;
            Prompt = Drive.MusicEnabled ? "Which rules kept everyone safe? Which one was just for fun?" : "Which rules got us to school safely?";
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
