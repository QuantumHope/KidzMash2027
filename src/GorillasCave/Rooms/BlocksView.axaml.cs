using Avalonia.Controls;
using Avalonia.Threading;

namespace GorillasCave.Rooms;

public partial class BlocksView : UserControl
{
    public BlocksView()
    {
        InitializeComponent();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(550) };
        timer.Tick += (_, _) => (DataContext as BlocksViewModel)?.Tick();
        AttachedToVisualTree += (_, _) => timer.Start();
        DetachedFromVisualTree += (_, _) =>
        {
            timer.Stop();
            (DataContext as BlocksViewModel)?.Pause();
        };
    }
}
