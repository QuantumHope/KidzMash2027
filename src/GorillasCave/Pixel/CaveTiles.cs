using Avalonia.Media;

namespace GorillasCave.Pixel;

/// <summary>
/// Paints the stone wall, floor and dirt as one small bitmap (one pixel for every 8 screen pixels).
/// Each surface repeats a 10×10 brick pattern; the letters a–d are its four shades.
/// </summary>
public static class CaveTiles
{
    public const int CellSize = 8;

    private sealed record Pattern(string[] Rows, Color A, Color B, Color C, Color D)
    {
        public Color At(int x, int y)
        {
            var row = Rows[((y % 10) + 10) % 10];
            return row[((x % 10) + 10) % 10] switch
            {
                'a' => A,
                'b' => B,
                'c' => C,
                _ => D,
            };
        }
    }

    private static readonly Pattern Wall = new(
        ["ddccaddcca", "dcdcaddcca", "ccccaccdca", "cbccacccca", "aaaaaaaaaa", "ddccaddcca", "dccdadccda", "cdccacccca", "ccccaccbca", "aaaaaaaaaa"],
        Color.Parse("#25253A"), Color.Parse("#2C2C40"), Color.Parse("#34344A"), Color.Parse("#45455E"));

    private static readonly Pattern Floor = new(
        ["ddccaddcca", "dbdcadccba", "ccccacccca", "ccccaccbca", "aaaaaaaaaa", "ddccaddcca", "dcccaddcca", "ccccacccda", "ccddacccca", "aaaaaaaaaa"],
        Color.Parse("#4E4E63"), Color.Parse("#5E5E75"), Color.Parse("#6E6E85"), Color.Parse("#8A8AA2"));

    private static readonly Pattern Dirt = new(
        ["ddccaddcca", "dcccadccda", "ccccacccca", "cbdcacccba", "aaaaaaaaaa", "ddccaddcca", "dcccadccca", "ccccacccca", "cdbcaccbda", "aaaaaaaaaa"],
        Color.Parse("#4F3520"), Color.Parse("#5C3F27"), Color.Parse("#6B4A2F"), Color.Parse("#7E5A3A"));

    private static readonly Pattern DeepWall = new(
        ["ddccaddcca", "dcccadbcca", "cbcdacdcca", "ccccacccca", "aaaaaaaaaa", "ddccaddcca", "ddbcadcbca", "ccccacccda", "ccccacccca", "aaaaaaaaaa"],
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
        var wall = deep ? DeepWall : Wall;
        var buffer = new PixelBuffer(w, h);

        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            var pattern = y < floorRow ? wall : y < dirtRow ? Floor : Dirt;
            buffer.Set(x, y, pattern.At(x, y));
        }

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

        return buffer;
    }
}
