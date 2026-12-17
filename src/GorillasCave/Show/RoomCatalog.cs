using GorillasCave.Rooms;

namespace GorillasCave.Show;

/// <summary>Every room the app knows how to build. rooms.json picks from these by id.</summary>
public static class RoomCatalog
{
    private static readonly Dictionary<string, (string Name, Func<RoomViewModel> Create)> Rooms = new(StringComparer.OrdinalIgnoreCase)
    {
        ["potions"] = ("Poison Potions", () => new PotionsViewModel()),
        ["liars"] = ("Two Guardians", () => new LiarsViewModel()),
        ["machines"] = ("Broken Machine", () => new MachinesViewModel()),
        ["doors"] = ("Three Doors", () => new DoorsViewModel()),
        ["golem"] = ("Password Golem", () => new GolemViewModel()),
        ["morality"] = ("Right and Wrong", () => new MoralityViewModel()),
        ["bigask"] = ("The Big Ask", () => new BigAskViewModel()),
    };

    /// <summary>The order used when rooms.json is missing. The Big Ask is the spare, so it starts switched off.</summary>
    public static IReadOnlyList<RoomInfo> DefaultRooms { get; } =
    [
        new("potions", "Poison Potions", true),
        new("liars", "Two Guardians", true),
        new("machines", "Broken Machine", true),
        new("doors", "Three Doors", true),
        new("golem", "Password Golem", true),
        new("morality", "Right and Wrong", true),
        new("bigask", "The Big Ask", false),
    ];

    public static bool IsKnown(string? id) => id is not null && Rooms.ContainsKey(id);

    public static string DefaultName(string id) => Rooms[id].Name;

    public static RoomViewModel Create(RoomInfo info, int level)
    {
        var room = Rooms[info.Id].Create();
        room.Name = info.Name;
        room.Level = level;
        return room;
    }
}
