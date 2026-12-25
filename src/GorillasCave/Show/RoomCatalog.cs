using GorillasCave.Rooms;

namespace GorillasCave.Show;

/// <summary>
/// How the cave entrance shows a room before you get there: a picture, its size, and a short line, like "Poison potions".
/// </summary>
public sealed record RoomPreview(string Sprite, string Line, int Scale, string? Recolor = null);

/// <summary>Every room the app knows how to build. rooms.json picks from these by id.</summary>
public static class RoomCatalog
{
    private sealed record Kind(string Name, Func<RoomViewModel> Create, RoomPreview? Preview);

    private static readonly Dictionary<string, Kind> Rooms = new(StringComparer.OrdinalIgnoreCase)
    {
        ["entrance"] = new("Cave Entrance", () => new EntranceViewModel(), null),
        ["potions"] = new("Poison Potions", () => new PotionsViewModel(), new("bottle", "Poison potions", 6, PotionsViewModel.Red)),
        ["liars"] = new("Two Guardians", () => new LiarsViewModel(), new("guardian", "Two clues to solve", 4)),
        ["deduction"] = new("Deduction at Work", () => new DeductionViewModel(), new("lens", "Clues at work", 5)),
        ["machines"] = new("Broken Machine", () => new MachinesViewModel(), new("machine", "A broken machine", 3)),
        ["doors"] = new("Three Doors", () => new DoorsViewModel(), new("door", "Three tricky doors", 3)),
        ["golem"] = new("Password Golem", () => new GolemViewModel(), new("golem", "A golem with a secret", 3)),
        ["blocks"] = new("Bug Patrol", () => new BlocksViewModel(), new("bug", "Runaway loops", 4)),
        ["morality"] = new("Robot Rescue", () => new MoralityViewModel(), new("robot", "A robot that needs rules", 4)),
        ["bigask"] = new("The Big Ask", () => new BigAskViewModel(), new("spider", "A wish gone wrong", 6)),
        ["treasure"] = new("Banana Vault", () => new TreasureViewModel(), null),
    };

    public static IReadOnlyList<RoomInfo> DefaultRooms { get; } =
    [
        new("entrance", "Cave Entrance", true),
        new("potions", "Poison Potions", true),
        new("doors", "Three Doors", true),
        new("liars", "Two Guardians", true),
        new("deduction", "Deduction at Work", false),
        new("machines", "Broken Machine", true),
        new("blocks", "Bug Patrol", true),
        new("morality", "Robot Rescue", true),
        new("bigask", "The Big Ask", true),
        new("golem", "Password Golem", true),
        new("treasure", "Banana Vault", true),
    ];

    public static bool IsKnown(string? id) => id is not null && Rooms.ContainsKey(id);

    public static string DefaultName(string id) => Rooms[id].Name;

    /// <summary>The picture and line the cave entrance uses for this room, or null for rooms it doesn't announce.</summary>
    public static RoomPreview? Preview(string id) => Rooms.TryGetValue(id, out var kind) ? kind.Preview : null;

    public static RoomViewModel Create(RoomInfo info, int level)
    {
        var room = Rooms[info.Id].Create();
        room.Id = info.Id;
        room.Name = info.Name;
        room.Level = level;
        return room;
    }
}
