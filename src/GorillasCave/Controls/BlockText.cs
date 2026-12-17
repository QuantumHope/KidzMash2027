using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using GorillasCave.Pixel;

namespace GorillasCave.Controls;

/// <summary>A heading drawn in the chunky block font.</summary>
public class BlockText : Control
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<BlockText, string?>(nameof(Text));

    public static readonly StyledProperty<double> PixelSizeProperty =
        AvaloniaProperty.Register<BlockText, double>(nameof(PixelSize), 6);

    public static readonly StyledProperty<Color> ColorProperty =
        AvaloniaProperty.Register<BlockText, Color>(nameof(Color), Palette.Ink);

    public static readonly StyledProperty<Color> ShadowProperty =
        AvaloniaProperty.Register<BlockText, Color>(nameof(Shadow), Colors.Transparent);

    private WriteableBitmap? _bitmap;

    static BlockText()
    {
        AffectsMeasure<BlockText>(TextProperty, PixelSizeProperty, ShadowProperty);
        AffectsRender<BlockText>(TextProperty, PixelSizeProperty, ColorProperty, ShadowProperty);
    }

    public BlockText()
    {
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
    }

    public string? Text { get => GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public double PixelSize { get => GetValue(PixelSizeProperty); set => SetValue(PixelSizeProperty, value); }
    public Color Color { get => GetValue(ColorProperty); set => SetValue(ColorProperty, value); }
    public Color Shadow { get => GetValue(ShadowProperty); set => SetValue(ShadowProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TextProperty || change.Property == ColorProperty || change.Property == ShadowProperty)
            _bitmap = null;
    }

    private WriteableBitmap? Bitmap()
    {
        if (string.IsNullOrEmpty(Text)) return null;
        return _bitmap ??= BlockFont.Render(Text, Color, Shadow.A == 0 ? null : Shadow).ToBitmap();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (string.IsNullOrEmpty(Text)) return default;
        int extra = Shadow.A == 0 ? 0 : 1;
        return new Size((BlockFont.MeasureWidth(Text) + extra) * PixelSize, (BlockFont.GlyphHeight + extra) * PixelSize);
    }

    public override void Render(DrawingContext context)
    {
        var bitmap = Bitmap();
        if (bitmap is null) return;
        var size = bitmap.PixelSize;
        context.DrawImage(bitmap, new Rect(0, 0, size.Width, size.Height), new Rect(0, 0, size.Width * PixelSize, size.Height * PixelSize));
    }
}
