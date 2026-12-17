using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using GorillasCave.Pixel;

namespace GorillasCave.Controls;

/// <summary>A wall torch with a flickering flame and a soft square glow. 112 wide, 160 tall.</summary>
public class Torch : Control
{
    private static readonly IBrush Handle = new SolidColorBrush(Color.Parse("#7A4E2A"));
    private static readonly IBrush HandleDark = new SolidColorBrush(Color.Parse("#4F3520"));
    private int _frame;

    public Torch()
    {
        Width = 112;
        Height = 160;
        IsHitTestVisible = false;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
    }

    public override void Render(DrawingContext context)
    {
        // Glow: two stacked squares, slightly breathing with the flame.
        double breathe = (_frame % 3) * 0.02;
        context.FillRectangle(new SolidColorBrush(Palette.TorchGlow, 0.10 + breathe), new Rect(0, 0, 112, 112));
        context.FillRectangle(new SolidColorBrush(Palette.TorchGlow, 0.12 + breathe), new Rect(24, 24, 64, 64));

        var flame = SpriteLibrary.Bitmap($"flame_{_frame % 3}");
        context.DrawImage(flame, new Rect(0, 0, flame.PixelSize.Width, flame.PixelSize.Height),
            new Rect(40, 32, flame.PixelSize.Width * 8, flame.PixelSize.Height * 8));

        context.FillRectangle(Handle, new Rect(48, 72, 16, 48));
        context.FillRectangle(HandleDark, new Rect(40, 72, 32, 8));
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        // Each torch starts on a different frame so a row of them doesn't flicker in lockstep.
        _frame = Random.Shared.Next(3);
        AnimationClock.Subscribe(OnTick);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        AnimationClock.Unsubscribe(OnTick);
        base.OnDetachedFromVisualTree(e);
    }

    private void OnTick(int frame)
    {
        if (frame % 2 != 0) return;
        _frame++;
        InvalidateVisual();
    }
}
