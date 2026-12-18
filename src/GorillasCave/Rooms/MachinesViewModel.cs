using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Rooms.Logic;
using GorillasCave.Audio;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

/// <summary>
/// Broken Machine: a sandwich robot runs a four-step program with one step in the wrong place.
/// Run it, laugh at the result, find the bug, move the step, run it again.
/// </summary>
public sealed partial class MachinesViewModel : RoomViewModel
{
    private DispatcherTimer? _timer;
    private int _runStep;
    private IReadOnlyList<string> _log = [];
    private SandwichResult _pendingResult;

    public MachinesViewModel() => Reset();

    public ObservableCollection<ProgramLine> Lines { get; } = [];

    [ObservableProperty] public partial string Prompt { get; set; } = "";
    [ObservableProperty] public partial string MachineSays { get; set; } = "";
    [ObservableProperty] public partial string? OutputSprite { get; set; }
    [ObservableProperty] public partial bool IsRunning { get; set; }
    [ObservableProperty] public partial int Runs { get; set; }
    [ObservableProperty] public partial bool IsFixed { get; set; }
    [ObservableProperty] public partial bool ShowMoral { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(MoveUpCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveDownCommand))]
    public partial ProgramLine? Selected { get; set; }

    public bool HasOutput => OutputSprite is not null;

    partial void OnOutputSpriteChanged(string? value) => OnPropertyChanged(nameof(HasOutput));

    public override bool Advance()
    {
        if (IsRunning)
        {
            FinishRun();
            return true;
        }
        if (Runs == 0)
        {
            Run();
            return true;
        }
        if (!IsFixed && Selected?.Step != SandwichStep.PeelBanana)
        {
            Select(Lines.First(l => l.Step == SandwichStep.PeelBanana));
            Prompt = "Here's the bug! We peel the banana AFTER it's in the sandwich.";
            return true;
        }
        if (!IsFixed)
        {
            if (CanMoveUp()) MoveUp();
            else UseFixedProgram();
            return true;
        }
        if (OutputSprite != "sandwich")
        {
            Run();
            return true;
        }
        if (!ShowMoral)
        {
            ShowMoral = true;
            Prompt = "That's debugging! The machine did exactly what we said. We found the step in the wrong place and fixed it.";
            Hint = "";
            Play(Cue.Idea);
            return true;
        }
        return false;
    }

    [RelayCommand]
    private void Select(ProgramLine line)
    {
        foreach (var l in Lines) l.IsSelected = l == line;
        Selected = line;
        Hint = "Move the step up or down, then Run";
    }

    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private void MoveUp() => Move(-1);

    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private void MoveDown() => Move(1);

    private bool CanMoveUp() => Selected is not null && Lines.IndexOf(Selected) > 0;
    private bool CanMoveDown() => Selected is not null && Lines.IndexOf(Selected) < Lines.Count - 1;

    private void Move(int delta)
    {
        if (Selected is null || IsRunning) return;
        int from = Lines.IndexOf(Selected);
        int to = from + delta;
        if (to < 0 || to >= Lines.Count) return;
        Lines.Move(from, to);
        Renumber();
        UpdateIsFixed();
        OutputSprite = null;
        MachineSays = "Program changed. Ready to run!";
        Prompt = IsFixed ? "Looks better. Let's run it again!" : "Hmm, is that the right order? Run it and see.";
        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void Run()
    {
        if (IsRunning) return;
        var (result, log) = SandwichMachine.Run(Lines.Select(l => l.Step));
        _log = log;
        _pendingResult = result;
        _runStep = 0;
        OutputSprite = null;
        IsRunning = true;
        Prompt = "Running the program...";
        Hint = "";
        _timer?.Stop();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(750) };
        _timer.Tick += (_, _) => StepRun();
        StepRun();
        _timer.Start();
    }

    private void StepRun()
    {
        if (_runStep >= Lines.Count)
        {
            FinishRun();
            return;
        }
        foreach (var l in Lines) l.IsRunning = false;
        Lines[_runStep].IsRunning = true;
        MachineSays = _log[_runStep];
        _runStep++;
        Play(Cue.Blip);
    }

    private void FinishRun()
    {
        _timer?.Stop();
        foreach (var l in Lines) l.IsRunning = false;
        IsRunning = false;
        Runs++;
        MachineSays = _log.Count > 0 ? _log[^1] : "";
        OutputSprite = _pendingResult switch
        {
            SandwichResult.Perfect => "sandwich",
            SandwichResult.PeelInside => "sandwich_yuck",
            SandwichResult.BananaOnFloor => "banana_peeled",
            _ => "bread",
        };
        Prompt = SandwichMachine.Explain(_pendingResult) + (_pendingResult == SandwichResult.Perfect ? "" : " Which step is in the wrong place?");
        Hint = _pendingResult == SandwichResult.Perfect ? "Press Next for the big idea" : "Click a step to pick it";
        Play(_pendingResult == SandwichResult.Perfect ? Cue.Cheer : Cue.Oops);
    }

    public override void Reset()
    {
        _timer?.Stop();
        Lines.Clear();
        foreach (var step in SandwichMachine.BuggyProgram) Lines.Add(new ProgramLine(step));
        Renumber();
        Selected = null;
        IsRunning = false;
        IsFixed = false;
        ShowMoral = false;
        Runs = 0;
        OutputSprite = null;
        MachineSays = "BEEP. I make banana sandwiches!";
        Prompt = "This robot follows its program exactly. Let's run it!";
        Hint = "Click Run";
    }

    /// <summary>Any order that makes a perfect sandwich counts as fixed, not just the one in the answer key.</summary>
    private void UpdateIsFixed() =>
        IsFixed = SandwichMachine.Run(Lines.Select(l => l.Step)).Result == SandwichResult.Perfect;

    /// <summary>The presenter's way out when the steps have been shuffled somewhere Next can't fix one move at a time.</summary>
    private void UseFixedProgram()
    {
        Lines.Clear();
        foreach (var step in SandwichMachine.FixedProgram) Lines.Add(new ProgramLine(step));
        Renumber();
        Selected = null;
        IsFixed = true;
        OutputSprite = null;
        MachineSays = "Program changed. Ready to run!";
        Prompt = "Let's put every step in a good order and run it again!";
    }

    private void Renumber()
    {
        for (int i = 0; i < Lines.Count; i++) Lines[i].Number = i + 1;
    }
}

public sealed partial class ProgramLine(SandwichStep step) : ObservableObject
{
    public SandwichStep Step { get; } = step;
    public string Text { get; } = SandwichMachine.Describe(step);

    [ObservableProperty] public partial int Number { get; set; }
    [ObservableProperty] public partial bool IsSelected { get; set; }
    [ObservableProperty] public partial bool IsRunning { get; set; }
}
