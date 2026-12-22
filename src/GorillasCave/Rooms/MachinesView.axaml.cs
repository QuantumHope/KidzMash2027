using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace GorillasCave.Rooms;

public partial class MachinesView : UserControl
{
    private Control? _picked;
    private Point _start;
    private int _target;

    public MachinesView() => InitializeComponent();

    private void Pick(object? sender, PointerPressedEventArgs e)
    {
        if (_picked != null || !e.GetCurrentPoint(Blocks).Properties.IsLeftButtonPressed ||
            e.Source is not Visual source || DataContext is not MachinesViewModel room) return;
        var item = source.GetSelfAndVisualAncestors().OfType<Control>()
            .FirstOrDefault(c => c.DataContext is ProgramLine);
        if (item?.DataContext is not ProgramLine line) return;
        _start = e.GetPosition(Blocks);
        _target = line.Number - 1;
        _picked = Blocks.ContainerFromIndex(_target);
        room.SelectCommand.Execute(line);
        e.Pointer.Capture(Blocks);
    }

    private void Drag(object? sender, PointerEventArgs e)
    {
        if (_picked == null) return;
        var delta = e.GetPosition(Blocks) - _start;
        var height = _picked.Bounds.Height;
        int from = Blocks.IndexFromContainer(_picked);
        if (height <= 0 || from < 0) return;
        _target = Math.Clamp(from + (int)Math.Round(delta.Y / height), 0, Blocks.ItemCount - 1);
        foreach (var item in Blocks.GetRealizedContainers())
        {
            int i = Blocks.IndexFromContainer(item);
            item.ZIndex = i == from ? 1 : 0;
            item.RenderTransform = i == from ? new TranslateTransform(10, delta.Y)
                : i > from && i <= _target ? new TranslateTransform(0, -height)
                : i < from && i >= _target ? new TranslateTransform(0, height) : null;
        }
    }

    private void Drop(object? sender, PointerReleasedEventArgs e)
    {
        if (_picked?.DataContext is not ProgramLine line || DataContext is not MachinesViewModel room) return;
        var point = e.GetPosition(Blocks);
        e.Pointer.Capture(null);
        if (new Rect(Blocks.Bounds.Size).Inflate(24).Contains(point))
            room.MoveTo(line, _target);
    }

    private void Cancel(object? sender, PointerCaptureLostEventArgs e)
    {
        _picked = null;
        foreach (var item in Blocks.GetRealizedContainers())
        {
            item.ZIndex = 0;
            item.RenderTransform = null;
        }
    }
}
