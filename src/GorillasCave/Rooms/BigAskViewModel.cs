using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Rooms.Logic;
using GorillasCave.Audio;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

/// <summary>
/// The Big Ask (spare room): plan a cave party with a pretend AI. It does what you ask and fills the gaps itself,
/// so unless someone says "No spiders!", the spiders get invited.
/// </summary>
public sealed partial class BigAskViewModel : RoomViewModel
{
    public BigAskViewModel()
    {
        Wishes = new ObservableCollection<WishChip>(PartyPlanner.Wishes.Select(w => new WishChip(w)));
        Reset();
    }

    public ObservableCollection<WishChip> Wishes { get; }
    public ObservableCollection<string> Plan { get; } = [];

    [ObservableProperty] public partial bool HasPlan { get; set; }
    [ObservableProperty] public partial bool SpidersInvited { get; set; }
    [ObservableProperty] public partial bool ShowMoral { get; set; }
    [ObservableProperty] public partial string Prompt { get; set; } = "";

    public override bool Advance()
    {
        if (!HasPlan)
        {
            if (!Wishes.Any(w => w.IsOn))
            {
                Wishes[0].IsOn = true;
                Wishes[1].IsOn = true;
            }
            AskAi();
        }
        else if (SpidersInvited)
        {
            Wishes.First(w => w.Text == PartyPlanner.NoSpiders).IsOn = true;
            AskAi();
        }
        else if (!ShowMoral)
        {
            ShowMoral = true;
            Prompt = "Tell an AI what you want, AND what you don't want.";
            Hint = "";
            Play(Cue.Idea);
        }
        else return false;
        return true;
    }

    [RelayCommand]
    private void Toggle(WishChip chip) => chip.IsOn = !chip.IsOn;

    [RelayCommand]
    private void AskAi()
    {
        var (plan, spiders) = PartyPlanner.Plan(Wishes.Where(w => w.IsOn).Select(w => w.Text));
        Plan.Clear();
        foreach (var line in plan) Plan.Add(line);
        HasPlan = true;
        SpidersInvited = spiders;
        Prompt = spiders ? "Uh oh. Nobody said anything about spiders..." : "A party with no surprises. Well asked!";
        Hint = spiders ? "Add the missing wish and ask again" : "Press Next for the big idea";
        Play(spiders ? Cue.Oops : Cue.Cheer);
    }

    public override void Reset()
    {
        foreach (var w in Wishes) w.IsOn = false;
        Plan.Clear();
        HasPlan = SpidersInvited = ShowMoral = false;
        Prompt = "Let's ask the cave AI to plan a party! What should we ask for?";
        Hint = "Click wishes, then Ask the AI";
    }
}

public sealed partial class WishChip(string text) : ObservableObject
{
    public string Text { get; } = text;

    [ObservableProperty] public partial bool IsOn { get; set; }
}
