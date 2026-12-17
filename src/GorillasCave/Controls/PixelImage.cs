using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using GorillasCave.Pixel;

namespace GorillasCave.Controls;

/// <summary>
/// Shows a <c>.px</c> sprite scaled up with hard pixel edges.
/// Set <see cref="Frames"/> to a comma-separated list of sprite names to animate between them.
/// </summary>
public class PixelImage : Control
{
    public static readonly StyledProperty<string?> SpriteProperty =
        AvaloniaProperty.Register<PixelImage, string?>(nameof(Sprite));

    public static readonly StyledProperty<string?> FramesProperty =
        AvaloniaProperty.Register<PixelImage, string?>(nameof(Frames));

    public static readonly StyledProperty<double> ScaleProperty =
        AvaloniaProperty.Register<PixelImage, double>(nameof(Scale), 4);

    public static readonly StyledProperty<string?> RecolorProperty =
        AvaloniaProperty.Register<PixelImage, string?>(nameof(Recolor));

    public static readonly StyledProperty<bool> FlipXProperty =
        AvaloniaProperty.Register<PixelImage, bool>(nameof(FlipX));

    public static readonly StyledProperty<bool> AnimateProperty =
        AvaloniaProperty.Register<PixelImage, bool>(nameof(Animate), true);

    private int _frame;

    static PixelImage()
    {
        AffectsMeasure<PixelImage>(SpriteProperty, FramesProperty, ScaleProperty);
        AffectsRender<PixelImage>(SpriteProperty, FramesProperty, ScaleProperty, RecolorProperty, FlipXProperty, AnimateProperty);
    }

    public PixelImage()
    {
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
    }

    public string? Sprite { get => GetValue(SpriteProperty); set => SetValue(SpriteProperty, value); }
    public string? Frames { get => GetValue(FramesProperty); set => SetValue(FramesProperty, value); }
    public double Scale { get => GetValue(ScaleProperty); set => SetValue(ScaleProperty, value); }
    public string? Recolor { get => GetValue(RecolorProperty); set => SetValue(RecolorProperty, value); }
    public bool FlipX { get => GetValue(FlipXProperty); set => SetValue(FlipXProperty, value); }
    public bool Animate { get => GetValue(AnimateProperty); set => SetValue(AnimateProperty, value); }

    private string? CurrentName()
    {
        if (!string.IsNullOrWhiteSpace(Frames))
        {
            var names = Frames.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (names.Length > 0) return names[(Animate ? _frame : 0) % names.Length];
        }
        return string.IsNullOrWhiteSpace(Sprite) ? null : Sprite;
    }

    private WriteableBitmap? CurrentBitmap()
    {
        var name = CurrentName();
        return name is null ? null : SpriteLibrary.Bitmap(name, Recolor, FlipX);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var name = CurrentName();
        if (name is null) return default;
        var sprite = SpriteLibrary.Get(name);
        return new Size(sprite.Width * Scale, sprite.Height * Scale);
    }

    public override void Render(DrawingContext context)
    {
        var bitmap = CurrentBitmap();
        if (bitmap is null) return;
        var size = bitmap.PixelSize;
        context.DrawImage(bitmap, new Rect(0, 0, size.Width, size.Height), new Rect(0, 0, size.Width * Scale, size.Height * Scale));
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        AnimationClock.Subscribe(OnTick);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        AnimationClock.Unsubscribe(OnTick);
        base.OnDetachedFromVisualTree(e);
    }

    private void OnTick(int frame)
    {
        if (string.IsNullOrWhiteSpace(Frames) || !Animate) return;
        _frame = frame;
        InvalidateVisual();
    }
}
