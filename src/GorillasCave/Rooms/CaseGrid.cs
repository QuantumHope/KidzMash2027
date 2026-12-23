using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GorillasCave.Rooms;

public sealed class CaseGrid(string[] rows, string[] columns, int[] matches)
{
    public string[] Rows => rows;
    public string[] Columns => columns;
    public CaseCell[] Cells { get; } = rows.SelectMany((row, i) =>
        columns.Select((column, j) => new CaseCell($"{row} / {column}", matches[i] == j))).ToArray();

    public static CaseGrid[] CreateCase()
    {
        string[] kids = ["Ada", "Bo", "Cy"];
        string[] items = ["Duck", "Badge", "Robot"];
        string[] places = ["Lab", "Stage", "Arcade"];
        return [new(kids, items, [2, 0, 1]), new(items, places, [1, 2, 0]), new(kids, places, [0, 1, 2])];
    }
}

public sealed partial class CaseCell(string label, bool match) : ObservableObject
{
    public string Label => label;
    public bool Correct => match ? Mark == "O" : Mark != "O";
    public string Fill => Mark switch { "O" => "#97E1A8", "X" => "#FFA899", _ => "#FFF6DC" };
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Fill))] public partial string Mark { get; set; } = "";

    [RelayCommand]
    private void Cycle() => Mark = Mark switch { "" => "X", "X" => "O", _ => "" };
    public void Reveal() => Mark = match ? "O" : "X";
    public void Reset() => Mark = "";
}
