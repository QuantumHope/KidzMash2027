using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using GorillasCave.Pixel;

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

    private WriteableBitmap? _bitmap;

    static DungeonBackdrop()
    {
        AffectsRender<DungeonBackdrop>(FloorTopProperty, StalactitesProperty, DeepProperty, SeedProperty, WorldWidthProperty, ScrollXProperty);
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

    public override void Render(DrawingContext context)
    {
        _bitmap ??= CaveTiles.Build((int)WorldWidth, 720, (int)FloorTop, Stalactites, Deep, Seed).ToBitmap();
        var size = _bitmap.PixelSize;
        int cell = CaveTiles.CellSize;
        // Snap the scroll to whole bricks' pixels so the art never shimmers.
        double offset = Math.Round(ScrollX / cell) * cell;
        context.DrawImage(_bitmap, new Rect(0, 0, size.Width, size.Height),
            new Rect(-offset, 0, size.Width * cell, size.Height * cell));
    }
}
