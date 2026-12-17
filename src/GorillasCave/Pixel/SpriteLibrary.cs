using System.Collections.Concurrent;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace GorillasCave.Pixel;

/// <summary>Loads sprites from Assets/Sprites and caches them, along with their recolored bitmaps.</summary>
public static class SpriteLibrary
{
    private static readonly ConcurrentDictionary<string, PixelSprite> Sprites = new();
    private static readonly ConcurrentDictionary<(string, string, bool), WriteableBitmap> Bitmaps = new();

    public static PixelSprite Get(string name) => Sprites.GetOrAdd(name, static n =>
    {
        var uri = new Uri($"avares://GorillasCave/Assets/Sprites/{n}.px");
        using var stream = AssetLoader.Open(uri);
        using var reader = new StreamReader(stream);
        return PixelSprite.Parse(n, reader.ReadToEnd());
    });

    public static WriteableBitmap Bitmap(string name, string? recolor = null, bool flipX = false) =>
        Bitmaps.GetOrAdd((name, recolor ?? "", flipX), static key =>
            Get(key.Item1).Render(PixelSprite.ParseRecolor(key.Item2), key.Item3).ToBitmap());
}
