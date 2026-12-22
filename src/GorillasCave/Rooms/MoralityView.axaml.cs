using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace GorillasCave.Rooms;

public partial class MoralityView : UserControl
{
    public MoralityView() => InitializeComponent();

    private Point _start;
    private Point _origin;

    private void Pick(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is not MoralityViewModel { Running: false } || Ghost.Content != null ||
            !e.GetCurrentPoint(Editor).Properties.IsLeftButtonPressed || e.Source is not Visual source) return;
        var item = source.GetSelfAndVisualAncestors().OfType<Panel>().FirstOrDefault(p => p.DataContext is RuleBlock);
        if (item?.DataContext is not RuleBlock block || item.TranslatePoint(default, Editor) is not Point origin) return;
        _origin = origin;
        _start = e.GetPosition(Editor);
        Ghost.Content = block;
        e.Pointer.Capture(Editor);
    }

    private void Drag(object? sender, PointerEventArgs e)
    {
        if (Ghost.Content == null) return;
        var delta = e.GetPosition(Editor) - _start;
        Canvas.SetLeft(Ghost, _origin.X + delta.X);
        Canvas.SetTop(Ghost, _origin.Y + delta.Y);
        Ghost.IsVisible = true;
    }

    private void Drop(object? sender, PointerReleasedEventArgs e)
    {
        if (Ghost.Content is not RuleBlock block || DataContext is not MoralityViewModel room) return;
        var point = e.GetPosition(Editor);
        var target = room.Available.Contains(block) ? ProgramArea.Bounds : Tray.Bounds;
        e.Pointer.Capture(null);
        if (target.Contains(point) || new Vector(_start.X - point.X, _start.Y - point.Y).Length < 8) room.Toggle(block);
    }

    private void Cancel(object? sender, PointerCaptureLostEventArgs e)
    {
        Ghost.IsVisible = false;
        Ghost.Content = null;
    }
}
