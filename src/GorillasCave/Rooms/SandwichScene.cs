using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using GorillasCave.Pixel;
using GorillasCave.Rooms.Logic;

namespace GorillasCave.Rooms;

public sealed class SandwichScene : Control
{
    public static readonly StyledProperty<int> PositionProperty =
        AvaloniaProperty.Register<SandwichScene, int>(nameof(Position));
    public int Position { get => GetValue(PositionProperty); set => SetValue(PositionProperty, value); }

    // Headless captures can sample any point in the current block.
    public static double? FreezeAt { get; set; }
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly Stopwatch _clock = new();
    private double _cursor;
    private IReadOnlyList<Workbench> _frames = [];

    public SandwichScene()
    {
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        DetachedFromVisualTree += (_, _) => _timer.Stop();
        _timer.Tick += (_, _) =>
        {
            // Follow the clicker, speeding up on a burst and reversing in place on Back.
            bool rewindingEdit = DataContext is MachinesViewModel room && _frames.Count > 0 && _frames != room.Frames;
            double distance = (rewindingEdit ? 0 : Position) - _cursor;
            double delta = Math.Min(.05, _clock.Elapsed.TotalSeconds) * Math.Max(1.15, Math.Abs(distance) * 1.15 + (rewindingEdit ? 2 : 0));
            _clock.Restart();
            _cursor += Math.Clamp(distance, -delta, delta);
            if (rewindingEdit && _cursor == 0) _frames = [];
            if (!rewindingEdit && _cursor == Position) _timer.Stop();
            InvalidateVisual();
        };
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != PositionProperty) return;
        if (FreezeAt is double progress)
            _cursor = Math.Max(0, Position - 1 + progress);
        else if (!_timer.IsEnabled)
        {
            _clock.Restart();
            _timer.Start();
        }
        InvalidateVisual();
    }

    private static double Ease(double t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static readonly IBrush Outline = Brush.Parse("#161323");
    private static readonly IBrush Gold = Brush.Parse("#E8B23A");
    private static readonly IBrush Steel = Brush.Parse("#8A8AA2");
    private static readonly IBrush Wood = Brush.Parse("#75432C");
    private static readonly IBrush Edge = Brush.Parse("#D08D50");
    private static readonly IBrush Blue = Brush.Parse("#6FA4E8");
    private static readonly IBrush Plate = Brush.Parse("#D4F8FF");
    private static readonly IBrush Shadow = Brush.Parse("#60000000");

    public override void Render(DrawingContext ctx)
    {
        if (DataContext is not MachinesViewModel room) return;
        // Keep the previous program while rewinding after an edit.
        if (_cursor == 0 || FreezeAt != null || _frames.Count == 0) _frames = room.Frames;
        int end = (int)Math.Ceiling(_cursor);
        var before = _frames[Math.Max(0, end - 1)];
        var after = _frames[end];
        double t = _cursor - end + 1;
        void Box(IBrush brush, double x, double y, double w, double h) =>
            ctx.FillRectangle(brush, new Rect(x, y, w, h));
        void Sprite(string name, double x, double y, double scale)
        {
            var image = SpriteLibrary.Bitmap(name);
            var size = image.PixelSize;
            ctx.DrawImage(image, new Rect(0, 0, size.Width, size.Height),
                new Rect(x, y, size.Width * scale, size.Height * scale));
        }

        Box(Shadow, 680, 598, 540, 12);
        foreach (int leg in new[] { 698, 1166 })
        {
            Box(Outline, leg, 512, 36, 92);
            Box(Wood, leg + 5, 516, 26, 83);
            Box(Edge, leg + 5, 530, 5, 69);
        }
        Box(Outline, 666, 490, 566, 36);
        Box(Wood, 671, 495, 556, 26);
        Box(Edge, 671, 495, 556, 8);
        Box(Steel, 985, 486, 172, 6);
        Box(Plate, 977, 482, 188, 6);

        Box(Outline, 769, 245, 22, 110);
        Box(Steel, 773, 249, 14, 100);
        Box(Outline, 769, 245, 511, 20);
        Box(Blue, 773, 249, 507, 12);
        Box(Shadow, 690, 490, 180, 6);
        Sprite("machine", 678, 334, 6);

        const double center = 1071;
        bool fetching = !before.Holding && after.Holding;
        bool dropping = after.Slices > before.Slices;
        double travel = fetching ? Ease(t / .46) - Ease((t - .54) / .46) : 0;
        bool fetchingFruit = !before.HoldingBanana && after.HoldingBanana;
        var target = before.First.Placed ? before.Second : before.First;
        double reach = fetchingFruit ? Ease(t / .5) - Ease((t - .5) / .5) : 0;
        double x = center + 285 * travel + (target.X + 35 - center) * reach;
        double lower = dropping ? Ease(t / .42) - Ease((t - .56) / .44) : 0;
        double tip = 315 + Math.Max(0, after.StackY - 345) * lower + (target.Y - 315) * reach;
        double grip = dropping || (before.HoldingBanana && !after.HoldingBanana) ? Ease((t - .4) / .14) - Ease((t - .78) / .22) : 0;
        if (before == after && end > 0) x += 10 * Math.Sin(t * Math.PI * 4) * Math.Sin(t * Math.PI);
        Box(Outline, x - 22, 239, 44, 32);
        Box(Gold, x - 18, 243, 36, 24);
        Box(Outline, x - 9, 271, 18, tip - 295);
        Box(Steel, x - 5, 271, 10, tip - 295);
        double jaw = 29 + grip * 20;
        Box(Gold, x - jaw, tip - 24, jaw * 2, 9);
        Box(Gold, x - jaw, tip - 15, 9, 19);
        Box(Gold, x + jaw - 9, tip - 15, 9, 19);

        if (before.Bottom) Sprite("bread", center - 54, 458, 6);
        DrawBanana(before.First, after.First);
        if (before.Middle) Sprite("bread", center - 54, before.MiddleY, 6);
        DrawBanana(before.Second, after.Second);
        if (before.Top) Sprite("bread", center - 54, before.TopY, 6);

        void DrawBanana(Banana from, Banana to)
        {
            double move = fetchingFruit && !from.Placed && from == target ? Ease((t - .5) / .5)
                : to.Placed && !from.Placed ? Ease((t - .4) / .6) : 0;
            double fruitX = from.X + (to.X - from.X) * move;
            double fruitY = from.Y + (to.Y - from.Y) * move;
            double peel = from.Peeled ? 1 : to.Peeled ? Ease(t) : 0;
            if (!before.HoldingBanana || from != target)
                fruitY -= 32 * Math.Sin(Math.PI * peel);
            if (peel > 0)
                using (ctx.PushClip(new Rect(fruitX + 70 * (1 - peel), fruitY, 70 * peel, 45)))
                    Sprite("banana_peeled", fruitX, fruitY, 5);
            if (peel < 1)
            {
                // Uncover the fruit from the stem, curling the loose skin down as it goes.
                double seam = 70 * (1 - peel);
                using (ctx.PushClip(new Rect(fruitX, fruitY, seam, 45)))
                    Sprite("banana", fruitX, fruitY, 5);
                for (int i = 0; i < 10 * Math.Sin(Math.PI * peel); i++)
                    Box(Gold, fruitX + seam + i * 4, fruitY + 33 - seam * .4 + i * i * .48, 7, 10);
            }
        }

        if (before.Holding || (fetching && t >= .5))
        {
            double fall = Math.Clamp((t - .46) / .32, 0, 1);
            double y = dropping && t >= .46 ? after.StackY - Math.Min(30, after.StackY - 315) * (1 - fall * fall) : tip;
            Sprite("bread", x - 54, y, 6);
        }
        if (end == _frames.Count - 1 && t == 1 && room.IsFixed && _frames == room.Frames)
        {
            // The machine falls in love with its lunch as the claw lets go.
            Box(Brush.Parse("#1E3A2A"), 714, 388, 48, 30);
            foreach (int eye in new[] { 716, 740 })
                DrawHeart(eye, 389, 4);
            Box(Brushes.LightGreen, 730, 414, 16, 4);
            Box(Brushes.LightGreen, 726, 410, 4, 4);
            Box(Brushes.LightGreen, 746, 410, 4, 4);
            DrawHeart(881, 348, 7);
            DrawHeart(923, 320, 4);
            Sprite("star", 968, 374, 4);
            Sprite("star", 1133, 353, 5);
        }

        void DrawHeart(int left, int top, int pixel)
        {
            var pink = Brush.Parse("#FF6386");
            Box(pink, left, top, 2 * pixel, pixel);
            Box(pink, left + 3 * pixel, top, 2 * pixel, pixel);
            Box(pink, left, top + pixel, 5 * pixel, 2 * pixel);
            Box(pink, left + pixel, top + 3 * pixel, 3 * pixel, pixel);
            Box(pink, left + 2 * pixel, top + 4 * pixel, pixel, pixel);
        }

        if (before.Stuck || (after.Stuck && t == 1))
        {
            Box(Brushes.Coral, 1170, 405, 12, 32);
            Box(Brushes.Coral, 1170, 444, 12, 12);
        }
    }
}
