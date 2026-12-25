using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using GorillasCave.Pixel;
using GorillasCave.Show;

namespace GorillasCave.Controls;

/// <summary>
/// The stone wall, floor and dirt behind every scene. Make it wider than the screen and change
/// <see cref="ScrollX"/> to slide it sideways for the walking scenes.
/// </summary>
public class DungeonBackdrop : Control
{
    public static readonly StyledProperty<double> FloorTopProperty =
        AvaloniaProperty.Register<DungeonBackdrop, double>(nameof(FloorTop), 560);

    public static readonly StyledProperty<bool> StalactitesProperty =
        AvaloniaProperty.Register<DungeonBackdrop, bool>(nameof(Stalactites), true);

    public static readonly StyledProperty<bool> DeepProperty =
        AvaloniaProperty.Register<DungeonBackdrop, bool>(nameof(Deep));

    public static readonly StyledProperty<int> SeedProperty =
        AvaloniaProperty.Register<DungeonBackdrop, int>(nameof(Seed), 7);

    public static readonly StyledProperty<double> WorldWidthProperty =
        AvaloniaProperty.Register<DungeonBackdrop, double>(nameof(WorldWidth), 1280);

    public static readonly StyledProperty<double> ScrollXProperty =
        AvaloniaProperty.Register<DungeonBackdrop, double>(nameof(ScrollX));

    public static readonly StyledProperty<Act> ChapterProperty =
        AvaloniaProperty.Register<DungeonBackdrop, Act>(nameof(Chapter));
    public Act Chapter { get => GetValue(ChapterProperty); set => SetValue(ChapterProperty, value); }

    private WriteableBitmap? _bitmap;

    static DungeonBackdrop()
    {
        AffectsRender<DungeonBackdrop>(ChapterProperty, FloorTopProperty, StalactitesProperty, DeepProperty, SeedProperty, WorldWidthProperty, ScrollXProperty);
    }

    public DungeonBackdrop()
    {
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        IsHitTestVisible = false;
    }

    public double FloorTop { get => GetValue(FloorTopProperty); set => SetValue(FloorTopProperty, value); }
    public bool Stalactites { get => GetValue(StalactitesProperty); set => SetValue(StalactitesProperty, value); }
    public bool Deep { get => GetValue(DeepProperty); set => SetValue(DeepProperty, value); }
    public int Seed { get => GetValue(SeedProperty); set => SetValue(SeedProperty, value); }
    public double WorldWidth { get => GetValue(WorldWidthProperty); set => SetValue(WorldWidthProperty, value); }
    public double ScrollX { get => GetValue(ScrollXProperty); set => SetValue(ScrollXProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != ScrollXProperty && change.Property != BoundsProperty)
            _bitmap = null;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        AnimationClock.Subscribe(Twinkle);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        AnimationClock.Unsubscribe(Twinkle);
        base.OnDetachedFromVisualTree(e);
    }

    private void Twinkle(int frame)
    {
        if (Stalactites && frame % 2 == 0) InvalidateVisual();
    }

    private static readonly IBrush Glow = Brush.Parse("#38FCE875");

    public override void Render(DrawingContext context)
    {
        _bitmap ??= CaveTiles.Build((int)WorldWidth, 720, (int)FloorTop, Stalactites, Deep, Seed, Chapter).ToBitmap();
        var size = _bitmap.PixelSize;
        int cell = CaveTiles.CellSize;
        // Snap the scroll to whole bricks' pixels so the art never shimmers.
        double offset = Math.Round(ScrollX / cell) * cell;
        context.DrawImage(_bitmap, new Rect(0, 0, size.Width, size.Height),
            new Rect(-offset, 0, size.Width * cell, size.Height * cell));
        if (Chapter == Act.Chance)
            for (int i = 0; i < 12; i++)
            {
                double x = 56 + (i % 6) * 288 - offset;
                double y = (AnimationClock.Frame * 23 + i * 149) % 526;
                context.FillRectangle(Brushes.LightCyan, new Rect(x, y, 5, 24));
            }
        if (!Stalactites) return;
        for (int i = 0; i < 24; i++)
        {
            double t = AnimationClock.Frame * 0.14 + i * 13 + Seed;
            double x = (i * 347 + Seed * 73) % WorldWidth - offset + 14 * Math.Sin(t);
            double y = 65 + i * 113 % 445 + 18 * Math.Cos(t * 0.6);
            if (Math.Sin(t * 1.4) < 0) continue;
            context.FillRectangle(Glow, new Rect(x - 4, y - 4, 12, 12));
            context.FillRectangle(Brushes.Khaki, new Rect(x, y, 4, 4));
        }
    }
}
