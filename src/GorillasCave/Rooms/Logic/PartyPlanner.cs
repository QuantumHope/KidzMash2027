namespace GorillasCave.Rooms.Logic;

/// <summary>
/// A pretend AI party planner for The Big Ask. It does what you ask, and fills every gap with whatever it likes,
/// which is how you end up with spiders at the party.
/// </summary>
public static class PartyPlanner
{
    public const string Bananas = "Lots of bananas";
    public const string Music = "Music";
    public const string Games = "Games";
    public const string NoSpiders = "No spiders!";

    public static IReadOnlyList<string> Wishes { get; } = [Bananas, Music, Games, NoSpiders];

    public static (IReadOnlyList<string> Plan, bool SpidersInvited) Plan(IEnumerable<string> wishes)
    {
        var set = wishes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var plan = new List<string>();
        if (set.Contains(Bananas)) plan.Add("A mountain of bananas.");
        if (set.Contains(Music)) plan.Add("A drum band of rock beetles.");
        if (set.Contains(Games)) plan.Add("Banana-peel slip and slide!");
        if (plan.Count == 0) plan.Add("A very quiet party with nothing at all.");

        bool spiders = !set.Contains(NoSpiders);
        plan.Add(spiders ? "Invited: everyone in the cave, including 200 spiders!" : "Invited: everyone in the cave. No spiders.");
        return (plan, spiders);
    }
}
