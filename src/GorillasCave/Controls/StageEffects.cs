using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using GorillasCave.Pixel;

namespace GorillasCave.Controls;

public enum StageScene { Camp, Award, Rain }

/// <summary>Decorative only. A presenter can move on during any frame.</summary>
public sealed class StageEffects : Control
{
    public static readonly StyledProperty<StageScene> SceneProperty =
        AvaloniaProperty.Register<StageEffects, StageScene>(nameof(Scene));
    public StageScene Scene { get => GetValue(SceneProperty); set => SetValue(SceneProperty, value); }
    public static readonly StyledProperty<string> KeySpriteProperty =
        AvaloniaProperty.Register<StageEffects, string>(nameof(KeySprite), "key");
    public string KeySprite { get => GetValue(KeySpriteProperty); set => SetValue(KeySpriteProperty, value); }
    public static int? FreezeAward { get; set; }
    private int _frame;
    private bool _playing;
    private static readonly IBrush Shade = Brush.Parse("#ED100B20");

    public StageEffects()
    {
        IsHitTestVisible = false;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        AttachedToVisualTree += (_, _) => Start();
        DetachedFromVisualTree += (_, _) => Stop();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty && VisualRoot != null) Start();
    }

    private void Start()
    {
        Stop();
        if (!IsVisible) return;
        _frame = 0;
        _playing = true;
        AnimationClock.Subscribe(Tick);
        InvalidateVisual();
    }

    private void Stop()
    {
        if (_playing) AnimationClock.Unsubscribe(Tick);
        _playing = false;
    }

    private void Tick(int tick)
    {
        if (++_frame >= 20 && Scene == StageScene.Award) Stop();
        InvalidateVisual();
    }

    public override void Render(DrawingContext ctx)
    {
        void Draw(string name, double x, double bottom, double scale, bool flip = false)
        {
            var sprite = SpriteLibrary.Bitmap(name, flipX: flip);
            var s = sprite.PixelSize;
            ctx.DrawImage(sprite, new Rect(0, 0, s.Width, s.Height),
                new Rect(Math.Round(x - s.Width * scale / 2), Math.Round(bottom - s.Height * scale), s.Width * scale, s.Height * scale));
        }
        int f = Scene == StageScene.Award ? FreezeAward ?? _frame : _frame;
        if (Scene == StageScene.Rain)
        {
            for (int i = 0; i < 32; i++)
                Draw("banana_gold", i * 131 % 1280, (97 * i + f * (12 + i % 8)) % 810, 2 + i % 3, i % 2 == 0);
            return;
        }
        if (Scene == StageScene.Camp)
        {
            ctx.FillRectangle(Shade, new Rect(48, 98, 360, 109));
            Draw("cap_a", 92, 194, 3);
            Draw("puffs_a", 154, 194, 3);
            Draw("scarf_a", 299, 194, 3, true);
            Draw("wizard_a", 364, 194, 2, true);
            ctx.FillRectangle(Brushes.Sienna, new Rect(188, 185, 81, 11));
            ctx.FillRectangle(Brushes.Peru, new Rect(199, 176, 60, 9));
            Draw($"flame_{f % 3}", 229, 181, 13);
            Draw($"flame_{(f + 1) % 3}", 206, 184, 6);
            Draw($"flame_{(f + 2) % 3}", 252, 184, 7);
            return;
        }
        if (f >= 20) return;
        using var fade = ctx.PushOpacity(Math.Min(1, (20 - f) / 4d));
        ctx.FillRectangle(Shade, new Rect(0, 0, 1280, 720));
        int opening = Math.Max(0, f - 10) * 16;
        Draw("door_open", 640, 536, 14);
        Draw("door_panel", 640 - opening, 536, 14);
        Draw("cap_a", 266, 550 - (f % 3) * 12, 6);
        Draw("puffs_a", 400, 550 - ((f + 1) % 3) * 12, 6);
        Draw("scarf_a", 873, 550 - ((f + 2) % 3) * 12, 6, true);
        Draw("gorilla_laugh", 1060, 554 - f % 2 * 16, 5, true);
        ctx.FillRectangle(Brushes.DarkGoldenrod, new Rect(491, 541, 298, 42));
        ctx.FillRectangle(Brushes.Gold, new Rect(476, 535, 328, 12));
        double fly = Math.Clamp((f - 12) / 7d, 0, 1);
        double y = 514 - Math.Min(1, f / 8d) * 280 + fly * 434;
        for (int i = 0; i < 16; i++)
        {
            double a = i * Math.PI / 8 + f * .16;
            Draw("star", 640 + 186 * Math.Cos(a), y - 46 + 109 * Math.Sin(a), 2 + i % 2);
        }
        Draw(KeySprite, 640 - 160 * fly, y, 16 - 11 * fly);
    }
}
