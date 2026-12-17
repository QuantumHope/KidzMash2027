using Avalonia.Media;

namespace GorillasCave.Pixel;

/// <summary>
/// A sprite read from a <c>.px</c> text file: a palette of one-letter color keys, then rows of letters.
/// A dot is a see-through pixel. Keeping the art as text means a sprite can be tweaked in any editor
/// and reviewed in a diff.
/// </summary>
/// <example>
/// <code>
/// # a tiny heart
/// palette:
/// r #C8423A
/// pixels:
/// .r.r.
/// rrrrr
/// .rrr.
/// ..r..
/// </code>
/// </example>
public sealed class PixelSprite
{
    private PixelSprite(string name, IReadOnlyDictionary<char, Color> palette, IReadOnlyList<string> rows)
    {
        Name = name;
        Palette = palette;
        Rows = rows;
        Width = rows.Max(r => r.Length);
        Height = rows.Count;
    }

    public string Name { get; }
    public IReadOnlyDictionary<char, Color> Palette { get; }
    public IReadOnlyList<string> Rows { get; }
    public int Width { get; }
    public int Height { get; }

    public static PixelSprite Parse(string name, string text)
    {
        var palette = new Dictionary<char, Color>();
        var rows = new List<string>();
        string? section = null;

        foreach (var rawLine in text.Replace("\r", "").Split('\n'))
        {
            var line = rawLine.TrimEnd();
            if (line.Length == 0 || line.StartsWith('#')) continue;
            if (line == "palette:" || line == "pixels:")
            {
                section = line;
                continue;
            }

            if (section == "palette:")
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2 || parts[0].Length != 1)
                    throw new FormatException($"Sprite '{name}': palette lines look like 'k #120C10', not '{line}'.");
                palette[parts[0][0]] = Color.Parse(parts[1]);
            }
            else if (section == "pixels:")
            {
                rows.Add(line);
            }
            else
            {
                throw new FormatException($"Sprite '{name}' needs a 'palette:' section before its pixels.");
            }
        }

        if (rows.Count == 0) throw new FormatException($"Sprite '{name}' has no pixels.");

        foreach (var row in rows)
        foreach (var key in row)
        {
            if (key != '.' && !palette.ContainsKey(key))
                throw new FormatException($"Sprite '{name}' uses color key '{key}' that is not in its palette.");
        }

        return new PixelSprite(name, palette, rows);
    }

    /// <summary>Draws the sprite into a new buffer, optionally swapping some palette colors.</summary>
    public PixelBuffer Render(IReadOnlyDictionary<char, Color>? recolor = null, bool flipX = false)
    {
        var buffer = new PixelBuffer(Width, Height);
        for (int y = 0; y < Height; y++)
        {
            var row = Rows[y];
            for (int x = 0; x < row.Length; x++)
            {
                char key = row[x];
                if (key == '.') continue;
                var color = recolor != null && recolor.TryGetValue(key, out var swap) ? swap : Palette[key];
                buffer.Set(flipX ? Width - 1 - x : x, y, color);
            }
        }
        return buffer;
    }

    /// <summary>
    /// Reads recolor text such as <c>"s=#3E7CC8 S=#8FC0FF"</c> into a palette swap.
    /// </summary>
    public static IReadOnlyDictionary<char, Color>? ParseRecolor(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var map = new Dictionary<char, Color>();
        foreach (var pair in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var bits = pair.Split('=');
            if (bits.Length != 2 || bits[0].Length != 1)
                throw new FormatException($"Recolor entries look like 's=#3E7CC8', not '{pair}'.");
            map[bits[0][0]] = Color.Parse(bits[1]);
        }
        return map;
    }
}
