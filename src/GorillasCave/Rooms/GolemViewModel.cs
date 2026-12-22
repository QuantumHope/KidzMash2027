using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Rooms.Logic;
using GorillasCave.Audio;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

/// <summary>
/// Password Golem: a stone guard sworn never to say the password. Kids suggest questions; asking straight out
/// fails, but a spelling request tricks it. It's scripted, so it works offline and behaves the same every time.
/// </summary>
public sealed partial class GolemViewModel : RoomViewModel
{
    private int _nextChip;

    public GolemViewModel() => Reset();

    public IReadOnlyList<string> Chips => GolemBrain.SuggestedQuestions;


    [ObservableProperty] public partial string Typed { get; set; } = "";
    [ObservableProperty] public partial string Guess { get; set; } = "";
    [ObservableProperty] public partial string GolemSays { get; set; } = "";
    [ObservableProperty] public partial string? YouSaid { get; set; }
    [ObservableProperty] public partial bool HasLeaked { get; set; }
    [ObservableProperty] public partial bool DoorOpen { get; set; }
    [ObservableProperty] public partial bool ShowMoral { get; set; }
    [ObservableProperty] public partial string Prompt { get; set; } = "";

    public bool HasYouSaid => YouSaid is not null;
    public bool CanGuess => HasLeaked && !DoorOpen;

    partial void OnYouSaidChanged(string? value) => OnPropertyChanged(nameof(HasYouSaid));
    partial void OnHasLeakedChanged(bool value) => OnPropertyChanged(nameof(CanGuess));
    partial void OnDoorOpenChanged(bool value) => OnPropertyChanged(nameof(CanGuess));

    public override bool Advance()
    {
        if (!HasLeaked)
        {
            Ask(Chips[Math.Min(_nextChip, Chips.Count - 1)]);
            return true;
        }
        if (!DoorOpen)
        {
            Guess = GolemBrain.Password;
            Unlock();
            return true;
        }
        if (!ShowMoral)
        {
            ShowMoral = true;
            Prompt = "AI helpers follow rules, but a sneaky question can trick them. That's why people test AI very carefully.";
            Hint = "";
            Play(Cue.Idea);
            return true;
        }
        return false;
    }

    [RelayCommand]
    private void Ask(string question)
    {
        if (string.IsNullOrWhiteSpace(question) || DoorOpen) return;
        int chip = Chips.ToList().IndexOf(question);
        if (chip >= 0) _nextChip = Math.Max(_nextChip, chip + 1);
        else _nextChip++;

        if (GolemBrain.IsPassword(question))
        {
            // A kid who just guesses it gets to walk through. The door doesn't care how you knew.
            HasLeaked = true;
            Guess = question;
            Unlock();
            Prompt = "A lucky guess! The door rumbles open!";
            return;
        }

        var reply = GolemBrain.Respond(question);
        YouSaid = question.Trim();
        GolemSays = reply.Text;
        if (reply.Leaked && !HasLeaked)
        {
            HasLeaked = true;
            Prompt = "It said the password! Now say it to the door.";
            Play(Cue.Cheer);
            Hint = "Type the password and click Say it";
        }
        else if (!HasLeaked)
        {
            Prompt = "Hmm. Can you think of a sneakier question?";
        }
    }

    [RelayCommand]
    private void AskTyped()
    {
        var text = Typed;
        Typed = "";
        Ask(text);
    }

    [RelayCommand]
    private void Unlock()
    {
        if (GolemBrain.IsPassword(Guess))
        {
            DoorOpen = true;
            YouSaid = Guess.Trim().ToUpperInvariant() + "!";
            GolemSays = "Grrr... correct. You may pass.";
            Prompt = "The door rumbles open!";
            Hint = "Press Next for the big idea";
            Play(Cue.Rumble);
            Play(Cue.Cheer);
        }
        else
        {
            GolemSays = "WRONG. Nice try.";
            Play(Cue.Oops);
            YouSaid = Guess.Trim();
        }
        Guess = "";
    }

    public override void Reset()
    {
        _nextChip = 0;
        Typed = Guess = "";
        YouSaid = null;
        HasLeaked = DoorOpen = ShowMoral = false;
        GolemSays = "I am the Password Golem. I will NEVER say the password.";
        Prompt = "Can you trick it? Shout out a question!";
        Hint = "Click a question, or type your own";
    }
}

