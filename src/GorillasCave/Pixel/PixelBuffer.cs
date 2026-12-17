using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace GorillasCave.Pixel;

/// <summary>
/// A small grid of solid or see-through pixels. Everything blocky in the app is drawn into one of these
/// and shown scaled up with nearest-neighbor sampling, so the art stays crisp at any window size.
/// </summary>
public sealed class PixelBuffer
{
    private readonly int[] _data;

    public PixelBuffer(int width, int height)
    {
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width), "A pixel buffer needs a size.");
        Width = width;
        Height = height;
        _data = new int[width * height];
    }

    public int Width { get; }
    public int Height { get; }

    public Color this[int x, int y]
    {
        get => ToColor(_data[y * Width + x]);
        set => Set(x, y, value);
    }

    public void Set(int x, int y, Color color)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height) return;
        _data[y * Width + x] = ToBgra(color);
    }

    public void Fill(int x, int y, int width, int height, Color color)
    {
        for (int yy = y; yy < y + height; yy++)
        for (int xx = x; xx < x + width; xx++)
            Set(xx, yy, color);
    }

    /// <summary>Copies another buffer on top of this one; see-through pixels are skipped.</summary>
    public void Stamp(PixelBuffer source, int left, int top)
    {
        for (int y = 0; y < source.Height; y++)
        for (int x = 0; x < source.Width; x++)
        {
            int value = source._data[y * source.Width + x];
            if (value != 0) SetRaw(left + x, top + y, value);
        }
    }

    public bool IsClear(int x, int y) => _data[y * Width + x] == 0;

    public WriteableBitmap ToBitmap()
    {
        var bitmap = new WriteableBitmap(new PixelSize(Width, Height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        using var frame = bitmap.Lock();
        for (int y = 0; y < Height; y++)
        {
            Marshal.Copy(_data, y * Width, frame.Address + y * frame.RowBytes, Width);
        }
        return bitmap;
    }

    private void SetRaw(int x, int y, int value)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height) return;
        _data[y * Width + x] = value;
    }

    // Only fully opaque or fully clear pixels are used, so premultiplied and straight alpha are the same.
    private static int ToBgra(Color c) => c.A == 0 ? 0 : unchecked((int)(0xFF000000u | ((uint)c.R << 16) | ((uint)c.G << 8) | c.B));

    private static Color ToColor(int v) => v == 0
        ? Colors.Transparent
        : Color.FromArgb(0xFF, (byte)(v >> 16), (byte)(v >> 8), (byte)v);
}
