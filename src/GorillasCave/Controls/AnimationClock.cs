using Avalonia.Threading;

namespace GorillasCave.Controls;

/// <summary>One shared ticker for torch flicker and walking frames, so everything animates in step.</summary>
public static class AnimationClock
{
    private static readonly DispatcherTimer Timer = new() { Interval = TimeSpan.FromMilliseconds(140) };
    private static int _subscribers;

    static AnimationClock()
    {
        Timer.Tick += (_, _) =>
        {
            Frame++;
            Tick?.Invoke(Frame);
        };
    }

    public static int Frame { get; private set; }

    private static event Action<int>? Tick;

    public static void Subscribe(Action<int> handler)
    {
        Tick += handler;
        if (++_subscribers == 1) Timer.Start();
    }

    public static void Unsubscribe(Action<int> handler)
    {
        Tick -= handler;
        if (--_subscribers <= 0)
        {
            _subscribers = 0;
            Timer.Stop();
        }
    }
}
