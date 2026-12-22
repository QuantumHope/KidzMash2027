using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using GorillasCave.Pixel;

namespace GorillasCave.Controls;

/// <summary>One burst from the chest, then a still prize while the presenter talks.</summary>
public sealed class TreasureBurst : Control
{
    private static readonly IBrush[] Confetti =
        [Brush.Parse("#FFE27A"), Brush.Parse("#FF7793"), Brush.Parse("#6FE8DE"), Brushes.Ivory];
    private static readonly IBrush[] Rays =
        [Brush.Parse("#55FFAF26"), Brush.Parse("#33FFAF26"), Brush.Parse("#18FFAF26")];
    public static int? FreezeFrame { get; set; }
    private int _frame;

    public TreasureBurst()
    {
        IsHitTestVisible = false;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        DetachedFromVisualTree += (_, _) => Stop();
        AttachedToVisualTree += (_, _) => Replay();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty && VisualRoot != null) Replay();
    }

    private bool _playing;
    private void Stop()
    {
        if (!_playing) return;
        AnimationClock.Unsubscribe(Tick);
        _playing = false;
    }

    private void Replay()
    {
        Stop();
        if (!IsVisible) return;
        _frame = FreezeFrame ?? 0;
        if (FreezeFrame is null)
        {
            AnimationClock.Subscribe(Tick);
            _playing = true;
        }
        InvalidateVisual();
    }

    private void Tick(int frame)
    {
        if (++_frame >= 13) Stop();
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        void Sprite(string name, int x, int y, int scale)
        {
            var bitmap = SpriteLibrary.Bitmap(name);
            var size = bitmap.PixelSize;
            context.DrawImage(bitmap, new Rect(0, 0, size.Width, size.Height),
                new Rect(x, y, size.Width * scale, size.Height * scale));
        }

        // Fan of stepped shafts of light behind the prize.
        for (int ray = -4; ray <= 4; ray++)
        for (int step = 0; step < 15; step++)
        {
            int width = 8 + step * 2;
            int x = 320 + ray * step * 4;
            context.FillRectangle(Rays[step / 5], new Rect(x - width / 2, 148 - step * 8, width, 8));
        }

        using (context.PushClip(new Rect(0, 36, 640, 188)))
        {
            for (int i = 0; i < 36; i++)
            {
                double t = (_frame - i % 3) / 10.0;
                if (t <= 0 || t >= 1) continue;
                double x = 320 + (i % 2 == 0 ? 1 : -1) * (270 + i * 53 % 340) * t;
                double y = 130 + 120 * t - (82 + i * 37 % 48) * 4 * t * (1 - t);
                context.FillRectangle(Confetti[i % 4], new Rect(Math.Round(x), Math.Round(y), 6, i % 3 == 0 ? 6 : 12));
            }
        }

        int rise = _frame switch { 0 => 0, 1 => 40, 2 => 64, 3 => 60, _ => 54 };
        Sprite("banana_gold", 272, 94 - rise, 6);
        Sprite("star", 148, 68, 5);
        Sprite("star", 454, 42, 4);
        Sprite("star", 90, 162, 3);
        Sprite("star", 516, 142, 3);
    }
}
