using Avalonia.Media;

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
    public static PixelBuffer Build(int width, int height, int floorTop, bool stalactites, bool deep, int seed)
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
        var buffer = new PixelBuffer(w, h);

        var stones = new Random(seed);
        PaintCourses(buffer, wall, 0, floorRow, stones);
        PaintCourses(buffer, Floor, floorRow, dirtRow, stones);
        PaintCourses(buffer, Dirt, dirtRow, h, stones);

        if (stalactites)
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

        if (stalactites) GrowVines(buffer, seed);
        return buffer;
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
