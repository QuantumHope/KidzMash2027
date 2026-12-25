using Avalonia.Media;
using GorillasCave.Show;

namespace GorillasCave.Pixel;

/// <summary>
/// Paints the stone wall, floor and dirt as one small bitmap (one pixel for every 8 screen pixels).
/// Wall courses use seeded stones of different sizes. The four shades give each stone a bevel.
/// </summary>
public static class CaveTiles
{
    public const int CellSize = 8;

    private sealed record Pattern(Color A, Color B, Color C, Color D);

    private static readonly Pattern Wall = new(
        Color.Parse("#25253A"), Color.Parse("#2C2C40"), Color.Parse("#34344A"), Color.Parse("#45455E"));

    private static readonly Pattern Floor = new(
        Color.Parse("#4E4E63"), Color.Parse("#5E5E75"), Color.Parse("#6E6E85"), Color.Parse("#8A8AA2"));

    private static readonly Pattern Dirt = new(
        Color.Parse("#4F3520"), Color.Parse("#5C3F27"), Color.Parse("#6B4A2F"), Color.Parse("#7E5A3A"));

    private static readonly Pattern DeepWall = new(
        Color.Parse("#1D1D2C"), Color.Parse("#232334"), Color.Parse("#2A2A3C"), Color.Parse("#38384E"));

    /// <summary>Builds the backdrop for a scene.</summary>
    /// <param name="width">Width in screen pixels.</param>
    /// <param name="height">Height in screen pixels.</param>
    /// <param name="floorTop">Where the 40-pixel stone floor starts; dirt fills everything below it.</param>
    /// <param name="stalactites">Whether rocky spikes hang from the ceiling.</param>
    /// <param name="deep">Use the darker wall, for the map.</param>
    /// <param name="seed">Changes where the spikes hang, so each scene looks a little different.</param>
    public static PixelBuffer Build(int width, int height, int floorTop, bool stalactites, bool deep, int seed, Act chapter = Act.Party)
    {
        int w = Math.Max(1, width / CellSize);
        int h = Math.Max(1, height / CellSize);
        int floorRow = floorTop / CellSize;
        int dirtRow = floorRow + 5;
        var wall = deep ? DeepWall : (seed % 3) switch
        {
            1 => Wall with { A = Color.Parse("#142837"), B = Color.Parse("#213746"),
                C = Color.Parse("#284451"), D = Color.Parse("#345462") },
            2 => Wall with { A = Color.Parse("#291F38"), B = Color.Parse("#372744"),
                C = Color.Parse("#413354"), D = Color.Parse("#554262") },
            _ => Wall
        };
        wall = chapter switch
        {
            Act.Chance => Stone("#09243C", "#0C3650", "#104760", "#185872"),
            Act.Logic => Stone("#38202A", "#522C2C", "#663735", "#884C36"),
            Act.Mischief => Stone("#100F30", "#221C46", "#272153", "#3E3273"),
            Act.Vault => Stone("#361A22", "#532725", "#713E28", "#90582C"),
            _ => wall
        };
        var buffer = new PixelBuffer(w, h);

        var stones = new Random(seed);
        PaintCourses(buffer, wall, 0, floorRow, stones);
        PaintCourses(buffer, Floor, floorRow, dirtRow, stones);
        PaintCourses(buffer, Dirt, dirtRow, h, stones);

        if (stalactites && chapter is Act.Party or Act.Chance)
        {
            var random = new Random(seed);
            int[] depths = [5, 10, 15];
            for (int x = random.Next(2, 6); x < w - 5; x += random.Next(9, 18))
            {
                int depth = depths[random.Next(depths.Length)];
                buffer.Fill(x, 0, 5, depth, Palette.Rock);
                buffer.Fill(x + 1, depth, 3, 2, Palette.Rock);
                buffer.Fill(x + 2, depth + 2, 2, 2, Palette.Rock);
            }
        }

        if (stalactites && chapter is Act.Party or Act.Chance) GrowVines(buffer, seed);
        Decorate(buffer, chapter, floorRow);
        return buffer;
    }

    private static Pattern Stone(string a, string b, string c, string d) =>
        new(Color.Parse(a), Color.Parse(b), Color.Parse(c), Color.Parse(d));

    private static void Decorate(PixelBuffer map, Act act, int floor)
    {
        void Tile(int x, int y, int w, int h, string color) => map.Fill(x, y, w, h, Color.Parse(color));
        for (int x = 7; x < map.Width + 10; x += 36)
        {
            switch (act)
            {
                case Act.Chance:
                    Tile(x - 2, 0, 7, floor, "#087594");
                    Tile(x, 0, 3, floor, "#23B4C9");
                    Tile(x + 3, 0, 1, floor, "#7CDEE6");
                    Tile(x - 4, floor - 2, 12, 2, "#73DFEB");
                    for (int j = 0; j < 3; j++)
                    {
                        int cx = x + 9 + j * 5, height = j == 1 ? 13 : 8;
                        Tile(cx, floor - height, 4, height, "#6250BF");
                        Tile(cx, floor - height, 2, height - 2, "#AC89FC");
                        Tile(cx + 1, floor - height - 2, 2, 3, "#DFC6FF");
                    }
                    Tile(x - 8, floor - 5, 2, 5, "#DBE5CE");
                    Tile(x - 11, floor - 6, 8, 2, "#EB4A88");
                    Tile(x - 9, floor - 8, 4, 2, "#FF9DBA");
                    break;
                case Act.Logic:
                case Act.Vault:
                    bool gold = act == Act.Vault;
                    Tile(x - 3, 0, 9, floor, "#351E25");
                    Tile(x - 2, 0, 6, floor, gold ? "#BB742B" : "#91452B");
                    Tile(x - 1, 0, 1, floor, gold ? "#FFE18B" : "#D1894E");
                    for (int y = 0; y < floor; y += 16)
                    {
                        Tile(x - 4, y, 11, 3, "#452330");
                        Tile(x - 4, y, 11, 1, "#D59A50");
                    }
                    if (gold)
                    {
                        for (int j = -14; j <= 14; j++)
                        {
                            int height = 12 - Math.Abs(j) * 2 / 3 + (j * j % 3);
                            Tile(x + j, floor - height, 1, height, "#BC7422");
                            Tile(x + j, floor - height, 1, 2, "#FFCF50");
                            Tile(x + j, floor - height + j * j % 5, 1, 1, "#FFF0A4");
                        }
                    }
                    else
                    {
                        for (int y = -10; y <= 10; y++)
                        for (int dx = -10; dx <= 10; dx++)
                        {
                            int r = dx * dx + y * y;
                            bool spoke = Math.Abs(dx) <= 1 || Math.Abs(y) <= 1;
                            if (r <= 64 && (r >= 36 || spoke) || r <= 100 && (spoke || Math.Abs(Math.Abs(dx) - Math.Abs(y)) <= 1))
                                Tile(x + dx, 39 + y, 1, 1, y < -4 ? "#EDAE53" : "#B77035");
                        }
                        Tile(x - 1, 38, 3, 3, "#48292B");
                    }
                    break;
                case Act.Mischief:
                    for (int j = 0; j < 3; j++)
                    {
                        int y = 8 + 3 * j;
                        Tile(x + 3 * j, y, 1, floor - y, j == 0 ? "#33D3D1" : "#9152BB");
                        Tile(x + 3 * j, y, 19, 1, "#7862B3");
                        Tile(x + 17 + 3 * j, y - 1, 3, 3, "#55F3E1");
                    }
                    Tile(x - 4, floor - 21, 14, 20, "#0B122C");
                    Tile(x - 3, floor - 20, 12, 18, "#453B7A");
                    for (int j = 0; j < 5; j++)
                    {
                        Tile(x - 2, floor - 19 + j * 3, 10, 2, "#161B4A");
                        Tile(x + 5, floor - 19 + j * 3, 2, 1, j % 2 == 0 ? "#5CE9B4" : "#ED5EA8");
                    }
                    break;
            }
        }
    }

    private static void PaintCourses(PixelBuffer buffer, Pattern stone, int start, int end, Random random)
    {
        for (int y = start; y < end;)
        {
            int height = Math.Min(end - y, random.Next(5, 10));
            for (int x = -random.Next(10); x < buffer.Width;)
            {
                int width = random.Next(7, 20);
                buffer.Fill(x, y, width, height, stone.A);
                var face = random.Next(4) == 0 ? stone.B : stone.C;
                buffer.Fill(x + 1, y, width - 1, height - 1, face);
                buffer.Fill(x + 2, y, width - 3, 1, face == stone.B ? stone.C : stone.D);
                buffer.Fill(x + 1, y + 1, 1, height - 2, stone.B);
                for (int i = 0; i < width / 4 && height > 3; i++)
                    buffer.Set(x + random.Next(2, width), y + random.Next(1, height - 1), stone.B);
                x += width;
            }
            y += height;
        }
    }

    private static void GrowVines(PixelBuffer buffer, int seed)
    {
        var random = new Random(seed + 37);
        var shade = Color.Parse("#112833");
        var stem = Color.Parse("#235245");
        var leaf = Color.Parse("#418356");
        var light = Color.Parse("#91BA55");
        for (int start = 2; start < buffer.Width; start += random.Next(7, 15))
        {
            int edge = Math.Min(start, buffer.Width - start);
            int length = edge < 9 ? random.Next(33, 61) : random.Next(5, 24);
            int x = start;
            for (int y = 0; y < length; y++)
            {
                if (y % 5 == 0) x += random.Next(-1, 2);
                buffer.Fill(x, y, 2, 1, shade);
                buffer.Set(x, y, stem);
                if (y % 4 != 1) continue;
                int direction = y % 8 == 1 ? 1 : -1;
                for (int i = 1; i <= 3; i++)
                {
                    int px = x + i * direction;
                    buffer.Fill(px, y + i - 1, 1, 3, shade);
                    buffer.Set(px, y + i - 1, i == 2 ? light : leaf);
                    buffer.Set(px, y + i, stem);
                }
            }
        }
    }
}
