using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using GorillasCave.Pixel;

namespace GorillasCave.Controls;

/// <summary>
/// A parchment panel with a chunky notched border and a hard drop shadow.
/// Put any content inside it; <see cref="Decorator.Padding"/> sets the inner margin.
/// </summary>
public class Parchment : Decorator
{
    public static readonly StyledProperty<Color> FillProperty =
        AvaloniaProperty.Register<Parchment, Color>(nameof(Fill), Palette.Parchment);

    public static readonly StyledProperty<bool> ShadowProperty =
        AvaloniaProperty.Register<Parchment, bool>(nameof(Shadow), true);

    private const double Edge = 4;

    static Parchment()
    {
        AffectsRender<Parchment>(FillProperty, ShadowProperty);
        PaddingProperty.OverrideDefaultValue<Parchment>(new Thickness(28, 20));
    }

    public Color Fill { get => GetValue(FillProperty); set => SetValue(FillProperty, value); }
    public bool Shadow { get => GetValue(ShadowProperty); set => SetValue(ShadowProperty, value); }

    public override void Render(DrawingContext context)
    {
        var b = Bounds;
        double w = b.Width, h = b.Height;
        if (w < Edge * 4 || h < Edge * 4) return;

        if (Shadow)
            Notched(context, new SolidColorBrush(Colors.Black, 0.35), 8, 8, w, h);

        var ink = new SolidColorBrush(Palette.Ink);
        Notched(context, ink, 0, 0, w, h);
        Notched(context, new SolidColorBrush(Fill), Edge, Edge, w - Edge * 2, h - Edge * 2);
        // A darker strip along the bottom edge gives the panel a little thickness.
        context.FillRectangle(new SolidColorBrush(Palette.ParchmentShade), new Rect(Edge * 2, h - Edge * 2, w - Edge * 4, Edge));
    }

    /// <summary>A rectangle with its four corner pixels cut away.</summary>
    private static void Notched(DrawingContext context, IBrush brush, double x, double y, double w, double h)
    {
        context.FillRectangle(brush, new Rect(x + Edge, y, w - Edge * 2, h));
        context.FillRectangle(brush, new Rect(x, y + Edge, Edge, h - Edge * 2));
        context.FillRectangle(brush, new Rect(x + w - Edge, y + Edge, Edge, h - Edge * 2));
    }
}
