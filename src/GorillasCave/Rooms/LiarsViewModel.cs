using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Audio;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

/// <summary>
/// Two Guardians: one always tells the truth, one always lies, and you get one question.
/// The safe door is on the left. Asking "Which door is safe?" gets two different answers, which doesn't help;
/// asking "What would the other one say?" makes both point at the WRONG door.
/// </summary>
public sealed partial class LiarsViewModel : RoomViewModel
{
    public const string LeftColors = "";
    public const string RightColors = "p=#9C6A5A q=#7A4E44 r=#C89A8A";

    public LiarsViewModel() => Reset();

    [ObservableProperty] public partial string Prompt { get; set; } = "";
    [ObservableProperty] public partial string? LeftSays { get; set; }
    [ObservableProperty] public partial string? RightSays { get; set; }
    [ObservableProperty] public partial bool AskedFirst { get; set; }
    [ObservableProperty] public partial bool AskedSecond { get; set; }
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenLeftCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenRightCommand))]
    public partial bool LeftOpen { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenLeftCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenRightCommand))]
    public partial bool RightOpen { get; set; }

    public bool CanAsk => !LeftOpen && !RightOpen;

    partial void OnLeftOpenChanged(bool value) => OnPropertyChanged(nameof(CanAsk));
    partial void OnRightOpenChanged(bool value) => OnPropertyChanged(nameof(CanAsk));

    public override bool Advance()
    {
        // Once a door is open the scene is settled; Next moves on (or R starts the room over).
        if (LeftOpen || RightOpen) return false;
        if (!AskedFirst) AskWhichDoor();
        else if (!AskedSecond) AskOther();
        else if (!LeftOpen) OpenLeft();
        else return false;
        return true;
    }

    [RelayCommand]
    private void AskWhichDoor()
    {
        AskedFirst = true;
        LeftSays = "The left door!";
        RightSays = "The right door!";
        Prompt = "They disagree, so that question did not help. Try the other one!";
        Play(Cue.Blip);
        Hint = "Ask the other question, or click a door";
    }

    [RelayCommand]
    private void AskOther()
    {
        AskedSecond = true;
        LeftSays = "\"The right door.\"";
        RightSays = "\"The right door.\"";
        Prompt = "Both point right, and one of them is lying. So the safe door is LEFT!";
        Play(Cue.Idea);
        Hint = "Click a door to open it";
    }

    [RelayCommand(CanExecute = nameof(CanAsk))]
    private void OpenLeft()
    {
        LeftOpen = true;
        LeftSays = RightSays = null;
        Prompt = "Treasure! When you can't trust the answers, ask a smarter question.";
        Hint = "";
        Play(Cue.Cheer);
    }

    [RelayCommand(CanExecute = nameof(CanAsk))]
    private void OpenRight()
    {
        RightOpen = true;
        LeftSays = RightSays = null;
        Prompt = "Bats! A whole cave of them. The liar fooled you this time.";
        Hint = "Press R to try again, or Next to move on";
        Play(Cue.Oops);
    }

    public override void Reset()
    {
        AskedFirst = AskedSecond = LeftOpen = RightOpen = false;
        LeftSays = RightSays = null;
        Prompt = "One always tells the truth. One always lies. Ask ONE question:";
        Hint = "Pick a question for the guardians";
    }
}
