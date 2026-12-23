using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Rooms.Logic;
using GorillasCave.Audio;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

public sealed partial class MachinesViewModel : RoomViewModel
{
    private readonly List<Workbench> _frames = [];
    private IReadOnlyList<string> _log = [];
    private SandwichResult _result;
    private bool _gaveHint;

    public MachinesViewModel() => Reset();

    public ObservableCollection<ProgramLine> Lines { get; } = [];
    public bool IsFixed => _result == SandwichResult.Perfect;
    [ObservableProperty] public partial Workbench Bench { get; set; } = new();
    [ObservableProperty] public partial string Prompt { get; set; } = "";
    [ObservableProperty] public partial string MachineSays { get; set; } = "";
    [ObservableProperty] public partial string? OutputSprite { get; set; }
    [ObservableProperty] public partial bool ShowMoral { get; set; }

    public string Progress => $"{Position} / {Lines.Count}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Progress))]
    [NotifyCanExecuteChangedFor(nameof(StepBackCommand), nameof(StepForwardCommand), nameof(RestartCommand))]
    public partial int Position { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(MoveUpCommand), nameof(MoveDownCommand))]
    public partial ProgramLine? Selected { get; set; }

    public override bool Advance()
    {
        if (CanForward()) StepForward();
        else if (!IsFixed && !_gaveHint)
        {
            _gaveHint = true;
            if (_result == SandwichResult.PeelInside)
            {
                Select(Lines.First(l => l.Step == SandwichStep.PeelBanana));
                Prompt = "Peel both bananas BEFORE dropping the first one over the plate.";
            }
            else Prompt = "Let's try a working program. Watch the order of the blocks.";
            Hint = "Drag a block or press Next for the fix";
        }
        else if (!IsFixed) Load(SandwichMachine.FixedProgram);
        else if (!ShowMoral)
        {
            ShowMoral = true;
            Prompt = "That's debugging! We fixed the order of the instructions.";
            Hint = "";
            Play(Cue.Idea);
        }
        else return false;
        return true;
    }

    [RelayCommand]
    private void Select(ProgramLine line)
    {
        foreach (var l in Lines) l.IsSelected = l == line;
        Selected = line;
    }

    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private void MoveUp() => MoveTo(Selected!, Lines.IndexOf(Selected!) - 1);

    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private void MoveDown() => MoveTo(Selected!, Lines.IndexOf(Selected!) + 1);

    private bool CanMoveUp() => Selected is not null && Lines.IndexOf(Selected) > 0;
    private bool CanMoveDown() => Selected is not null && Lines.IndexOf(Selected) < Lines.Count - 1;

    public void MoveTo(ProgramLine line, int to)
    {
        int from = Lines.IndexOf(line);
        if (from < 0 || from == to || to < 0 || to >= Lines.Count) return;
        Lines.Move(from, to);
        Select(line);
        Prepare();
    }

    private bool CanBack() => Position > 0;
    private bool CanForward() => Position < Lines.Count;

    [RelayCommand(CanExecute = nameof(CanBack))]
    private void StepBack() => Seek(Position - 1);

    [RelayCommand(CanExecute = nameof(CanBack))]
    private void Restart() => Seek(0);

    [RelayCommand(CanExecute = nameof(CanForward))]
    private void StepForward()
    {
        if (!CanForward()) return;
        Seek(Position + 1);
        Play(CanForward() ? Cue.Blip : IsFixed ? Cue.Cheer : Cue.Oops);
    }

    private void Seek(int position)
    {
        if (position < 0 || position > Lines.Count) return;
        Position = position;
        _gaveHint = ShowMoral = false;
        foreach (var line in Lines) line.IsRunning = line.Number == position;
        Bench = position == 0 ? new() : _frames[position - 1];
        MachineSays = position == 0 ? "BEEP. Ready to build a double-decker!" : _log[position - 1];
        OutputSprite = CanForward() ? null : _result switch
        {
            SandwichResult.Perfect => "sandwich",
            SandwichResult.PeelInside => "sandwich_yuck",
            _ => null
        };
        Prompt = CanForward() ? "What will the robot do next? Follow the blocks in order." : SandwichMachine.Explain(_result);
        Hint = CanForward() ? "Drag blocks to reorder • Forward runs one block"
            : IsFixed ? "Press Next for the big idea" : "Drag a block to fix the program";
    }

    public override void Reset() => Load(SandwichMachine.BuggyProgram);

    private void Load(IEnumerable<SandwichStep> steps)
    {
        Selected = null;
        Lines.Clear();
        foreach (var step in steps) Lines.Add(new ProgramLine(step));
        Prepare();
    }

    private void Prepare()
    {
        for (int i = 0; i < Lines.Count; i++) Lines[i].Number = i + 1;
        _frames.Clear();
        (_result, _log) = SandwichMachine.Run(Lines.Select(l => l.Step), _frames);
        OnPropertyChanged(nameof(IsFixed));
        Seek(0);
        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();
    }
}

public sealed partial class ProgramLine(SandwichStep step) : ObservableObject
{
    public SandwichStep Step { get; } = step;
    public string Icon => Step switch
    {
        SandwichStep.GetBanana or SandwichStep.DropBanana => "banana",
        SandwichStep.PeelBanana => "banana_peeled",
        _ => "bread"
    };
    public string Color => Step switch
    {
        SandwichStep.GetBread => "#2466C3",
        SandwichStep.DropBread or SandwichStep.DropBanana => "#6947BB",
        SandwichStep.PeelBanana => "#B34A09",
        _ => "#087666"
    };
    public string Text { get; } = SandwichMachine.Describe(step);
    [ObservableProperty] public partial int Number { get; set; }
    [ObservableProperty] public partial bool IsSelected { get; set; }
    [ObservableProperty] public partial bool IsRunning { get; set; }
}
