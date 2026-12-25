using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using GorillasCave.Show;

namespace GorillasCave.Controls;

/// <summary>
/// The gorilla, alive: it breathes while standing, hops with stars on a cheer and shakes on an oops.
/// Bump <see cref="MoodStamp"/> to play <see cref="Mood"/> again (the same mood twice in a row still replays).
/// </summary>
public class ReactingGorilla : Canvas
{
    public static readonly StyledProperty<GorillaMood> MoodProperty =
        AvaloniaProperty.Register<ReactingGorilla, GorillaMood>(nameof(Mood));

    public static readonly StyledProperty<int> MoodStampProperty =
        AvaloniaProperty.Register<ReactingGorilla, int>(nameof(MoodStamp));

    public static readonly StyledProperty<double> ScaleProperty =
        AvaloniaProperty.Register<ReactingGorilla, double>(nameof(Scale), 4);

    public static readonly StyledProperty<bool> FlipXProperty =
        AvaloniaProperty.Register<ReactingGorilla, bool>(nameof(FlipX));

    /// <summary>Seconds between replays of <see cref="Mood"/> (0 plays it only when asked). The finale gorilla keeps celebrating.</summary>
    public static readonly StyledProperty<double> RepeatEveryProperty =
        AvaloniaProperty.Register<ReactingGorilla, double>(nameof(RepeatEvery));

    /// <summary>For screenshots: draw every gorilla as if this many seconds into its mood, and don't animate.</summary>
    public static double? FreezeAt { get; set; }

    public static readonly StyledProperty<bool> PeelHatProperty =
        AvaloniaProperty.Register<ReactingGorilla, bool>(nameof(PeelHat));
    public bool PeelHat { get => GetValue(PeelHatProperty); set => SetValue(PeelHatProperty, value); }

    private readonly RotateTransform _tilt = new();
    private readonly Border _drop = new() { Background = Brushes.Aqua, IsVisible = false };
    private readonly PixelImage _hand = new() { Sprite = "gorilla_hand", IsVisible = false };
    private readonly PixelImage _hat = new() { Sprite = "peel_hat", IsVisible = false };
    private readonly PixelImage _body = new() { Sprite = "gorilla_a" };
    private readonly PixelImage _starLeft = new() { Sprite = "star", IsVisible = false };
    private readonly PixelImage _starRight = new() { Sprite = "star", IsVisible = false };
    private readonly Border _shadow = new() { Background = new SolidColorBrush(Color.Parse("#59000000")) };
    private readonly TranslateTransform _move = new();
    private DispatcherTimer? _timer;
    private DateTime _started;
    private int _idleFrame;

    static ReactingGorilla()
    {
        AffectsMeasure<ReactingGorilla>(ScaleProperty);
    }

    public ReactingGorilla()
    {
        IsHitTestVisible = false;
        _body.RenderTransform = new TransformGroup { Children = { _tilt, _move } };
        Children.Add(_drop);
        Children.Add(_shadow);
        Children.Add(_body);
        Children.Add(_hat);
        Children.Add(_hand);
        Children.Add(_starLeft);
        Children.Add(_starRight);
        Layout();
    }

    public GorillaMood Mood { get => GetValue(MoodProperty); set => SetValue(MoodProperty, value); }
    public int MoodStamp { get => GetValue(MoodStampProperty); set => SetValue(MoodStampProperty, value); }
    public double Scale { get => GetValue(ScaleProperty); set => SetValue(ScaleProperty, value); }
    public bool FlipX { get => GetValue(FlipXProperty); set => SetValue(FlipXProperty, value); }
    public double RepeatEvery { get => GetValue(RepeatEveryProperty); set => SetValue(RepeatEveryProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ScaleProperty || change.Property == FlipXProperty || change.Property == PeelHatProperty) Layout();
        else if (change.Property == MoodStampProperty || change.Property == MoodProperty) Start();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        base.MeasureOverride(availableSize);
        return new Size(48 * Scale, 35 * Scale);
    }

    private void Layout()
    {
        double s = Scale;
        _body.Scale = s;
        _body.FlipX = FlipX;
        _hat.IsVisible = PeelHat;
        _hat.Scale = s;
        SetLeft(_hat, (FlipX ? 1 : 27) * s);
        _starLeft.Scale = _starRight.Scale = Math.Max(2, s * 0.75);
        SetLeft(_starLeft, -4 * s);
        SetTop(_starLeft, -6 * s);
        SetLeft(_starRight, 42 * s);
        SetTop(_starRight, -10 * s);
        _shadow.Width = 40 * s;
        _shadow.Height = Math.Max(4, 2 * s);
        SetLeft(_shadow, 4 * s);
        SetTop(_shadow, 34 * s);
        Pose(Mood, FreezeAt ?? 0);
    }

    private void Start()
    {
        _timer?.Stop();
        _started = DateTime.UtcNow;
        if (FreezeAt is { } frozen)
        {
            Pose(Mood, frozen);
            return;
        }
        Pose(Mood, 0);
        if (GorillaMotion.Duration(Mood) <= 0 || VisualRoot is null) return;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        _timer.Tick += (_, _) =>
        {
            double t = (DateTime.UtcNow - _started).TotalSeconds;
            Pose(Mood, t);
            if (t >= GorillaMotion.Duration(Mood)) _timer?.Stop();
        };
        _timer.Start();
    }

    private void Pose(GorillaMood mood, double seconds)
    {
        var (x, y) = GorillaMotion.Offset(mood, seconds);
        bool reacting = seconds < GorillaMotion.Duration(mood);
        if (!reacting) y = GorillaMotion.IdleBob(_idleFrame);
        _move.X = x * Scale;
        _move.Y = y * Scale;
        if (PeelHat)
        {
            // The peel lags behind on the way down, then lands on his head.
            double lift = mood == GorillaMood.Cheer && seconds < GorillaMotion.CheerSeconds
                ? -4 * Math.Pow(Math.Sin(seconds * Math.PI * 3 / GorillaMotion.CheerSeconds), 2) : 0;
            SetTop(_hat, (y - 8 + Math.Round(lift)) * Scale);
        }
        bool stars = GorillaMotion.ShowsStars(mood, seconds);
        _starLeft.IsVisible = _starRight.IsVisible = stars;
        _tilt.Angle = !reacting ? 0 : mood switch
        {
            GorillaMood.Tumble => -65 * Math.Sin(seconds * Math.PI / 1.5),
            GorillaMood.Dance => 12 * Math.Sin(seconds * Math.PI * 4),
            _ => 0
        };
        _hand.IsVisible = reacting && mood is GorillaMood.Facepalm or GorillaMood.Scratch;
        if (_hand.IsVisible)
        {
            _hand.Scale = Scale;
            SetLeft(_hand, (mood == GorillaMood.Facepalm ? 33 : 27) * Scale);
            double height = mood == GorillaMood.Facepalm ? 7 + 14 * Math.Max(0, 1 - seconds * 5)
                : -2 + Math.Round(2 * Math.Sin(seconds * 22));
            SetTop(_hand, height * Scale);
        }
        _drop.IsVisible = reacting && mood == GorillaMood.Sweat;
        if (_drop.IsVisible)
        {
            _drop.Width = 3 * Scale;
            _drop.Height = 5 * Scale;
            SetLeft(_drop, 45 * Scale);
            SetTop(_drop, (seconds * 2 % 1) * 20 * Scale);
        }
        _body.Sprite = stars || reacting && mood == GorillaMood.Dance ? "gorilla_laugh"
            : reacting && mood == GorillaMood.Tumble ? "gorilla_down" : "gorilla_a";
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        AnimationClock.Subscribe(OnTick);
        if (RepeatEvery > 0) Start();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _timer?.Stop();
        AnimationClock.Unsubscribe(OnTick);
        base.OnDetachedFromVisualTree(e);
    }

    private void OnTick(int frame)
    {
        if (FreezeAt is not null || _timer is { IsEnabled: true }) return;
        if (RepeatEvery > 0 && (DateTime.UtcNow - _started).TotalSeconds >= RepeatEvery)
        {
            Start();
            return;
        }
        _idleFrame = frame;
        Pose(GorillaMood.Idle, 0);
    }
}
