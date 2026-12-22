using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace GorillasCave.Controls;

/// <summary>The kids and Matthew-Hope, with their feet on the bottom edge.</summary>
public sealed class Adventurers : Canvas
{
    public static readonly StyledProperty<bool> WalkingProperty =
        AvaloniaProperty.Register<Adventurers, bool>(nameof(Walking));

    public bool Walking
    {
        get => GetValue(WalkingProperty);
        set => SetValue(WalkingProperty, value);
    }

    public Adventurers()
    {
        Width = 450;
        Height = 185;
        IsHitTestVisible = false;
        AddWalker("cap", 0, 4, reverse: true);
        AddWalker("puffs", 90, 5);
        AddWalker("scarf", 190, 5, reverse: true);
        // Draw the handle behind the wizard's closed hand.
        Place(new Torch(), 358, -1);
        AddWalker("wizard", 294, 5);
    }

    private void AddWalker(string name, int x, int scale, bool reverse = false)
    {
        var walker = new PixelImage { Scale = scale };
        var sprite = Pixel.SpriteLibrary.Get(name + "_a");
        Place(new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(90, 0, 0, 0)),
            Width = sprite.Width * scale,
            Height = 6,
        }, x, Height - 3);
        walker.Frames = reverse ? $"{name}_b,{name}_a" : $"{name}_a,{name}_b";
        walker[!PixelImage.AnimateProperty] = this[!WalkingProperty];
        Place(walker, x, Height - sprite.Height * scale);
    }

    private void Place(Control child, double x, double y)
    {
        SetLeft(child, x);
        SetTop(child, y);
        Children.Add(child);
    }
}
