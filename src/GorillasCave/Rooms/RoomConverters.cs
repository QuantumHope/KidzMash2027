using Avalonia.Data.Converters;
using Avalonia.Media;
using GorillasCave.Pixel;

namespace GorillasCave.Rooms;

public static class RoomConverters
{
    /// <summary>Gold for the picked item, parchment otherwise.</summary>
    public static readonly IValueConverter PickedFill =
        new FuncValueConverter<bool, Color>(picked => picked ? Palette.Gold : Palette.Parchment);

    /// <summary>Fully visible when true, invisible (but still taking up room) when false, so layouts don't jump.</summary>
    public static readonly IValueConverter ShowIf =
        new FuncValueConverter<bool, double>(show => show ? 1 : 0);

    /// <summary>Highlights the rule that was just added.</summary>
    public static readonly IValueConverter NewLineBrush =
        new FuncValueConverter<bool, IBrush>(isNew => isNew ? new SolidColorBrush(Palette.Highlight) : Brushes.Transparent);
}
