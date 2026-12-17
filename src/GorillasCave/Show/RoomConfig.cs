using System.Text.Json;

namespace GorillasCave.Show;

/// <summary>One line of rooms.json: which room, what to call it on screen, and whether it's in today's show.</summary>
public sealed record RoomInfo(string Id, string Name, bool Enabled);

/// <summary>
/// Reads rooms.json, which sets the order of the rooms and which ones are switched on.
/// The file sits next to the app, so the order can change without rebuilding.
/// </summary>
public static class RoomConfig
{
    public const string FileName = "rooms.json";

    public static string DefaultPath => Path.Combine(AppContext.BaseDirectory, FileName);

    /// <summary>Loads the rooms to play, in order. Problems are reported in <paramref name="warnings"/> rather than thrown,
    /// so a typo in the file never stops the show: the app falls back to the built-in order.</summary>
    public static IReadOnlyList<RoomInfo> Load(string path, out IReadOnlyList<string> warnings)
    {
        var problems = new List<string>();
        warnings = problems;

        if (!File.Exists(path))
        {
            problems.Add($"{Path.GetFileName(path)} wasn't found, so the built-in room order is used.");
            return RoomCatalog.DefaultRooms.Where(r => r.Enabled).ToList();
        }

        try
        {
            return Parse(File.ReadAllText(path), problems);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            problems.Add($"{Path.GetFileName(path)} couldn't be read ({ex.Message}), so the built-in room order is used.");
            return RoomCatalog.DefaultRooms.Where(r => r.Enabled).ToList();
        }
    }

    public static IReadOnlyList<RoomInfo> Parse(string json, List<string> problems)
    {
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        });

        if (document.RootElement.ValueKind != JsonValueKind.Object
            || !document.RootElement.TryGetProperty("rooms", out var rooms)
            || rooms.ValueKind != JsonValueKind.Array)
        {
            problems.Add("rooms.json needs a \"rooms\" list, so the built-in room order is used.");
            return RoomCatalog.DefaultRooms.Where(r => r.Enabled).ToList();
        }

        var result = new List<RoomInfo>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in rooms.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                problems.Add($"Skipped {item.GetRawText()}: each room needs to look like {{ \"id\": \"potions\" }}.");
                continue;
            }

            var id = Text(item, "id")?.Trim() ?? "";
            if (!RoomCatalog.IsKnown(id))
            {
                problems.Add($"Skipped room \"{id}\": there's no room with that id.");
                continue;
            }
            if (!seen.Add(id))
            {
                problems.Add($"Skipped room \"{id}\": it's listed twice.");
                continue;
            }

            var name = Text(item, "name") is { Length: > 0 } n ? n : RoomCatalog.DefaultName(id);
            // "on": false switches a room off. "enabled" works too. A room with neither is on.
            bool enabled = IsOn(item, "on", id, problems) && IsOn(item, "enabled", id, problems);
            if (enabled) result.Add(new RoomInfo(id.ToLowerInvariant(), name, true));
        }

        if (result.Count == 0)
        {
            problems.Add("rooms.json has no rooms switched on, so the built-in room order is used.");
            return RoomCatalog.DefaultRooms.Where(r => r.Enabled).ToList();
        }

        return result;
    }

    private static string? Text(JsonElement item, string property) =>
        item.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>Only true or false switch a room. Anything else ("false" in quotes, 0, null) leaves the room out,
    /// with a warning, since leaving a room out by mistake is easier to spot than an extra one.</summary>
    private static bool IsOn(JsonElement item, string property, string id, List<string> problems)
    {
        if (!item.TryGetProperty(property, out var value)) return true;
        switch (value.ValueKind)
        {
            case JsonValueKind.True: return true;
            case JsonValueKind.False: return false;
            default:
                problems.Add($"Room \"{id}\": \"{property}\" should be true or false (no quotes), so it's switched off.");
                return false;
        }
    }
}
