using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GorillasCave.Rooms;

public sealed record Monkey(string Name, string Sprite, string Fruit);

public sealed record FruitClue(Monkey Suspect, string Fruit)
{
    public string Label => $"{Suspect.Name} didn't eat the {Fruit}";
}

public sealed class BananaCase
{
    public IReadOnlyList<Monkey> Monkeys { get; } =
    [
        new("Pip", "pip", "grapes"),
        new("Coco", "coco", "banana"),
        new("Zig", "zig", "apple")
    ];

    public IReadOnlyList<string> Fruits { get; } = ["apple", "banana", "grapes"];
    public IReadOnlyList<FruitClue> Clues { get; }
    public IReadOnlyList<FruitCell> Cells { get; }

    public BananaCase()
    {
        Clues = [new(Monkeys[0], "apple"), new(Monkeys[1], "apple"), new(Monkeys[0], "banana")];
        Cells = Monkeys.SelectMany(m => Fruits.Select(f => new FruitCell(m, f))).ToArray();
    }
}

public sealed partial class FruitCell(Monkey monkey, string fruit) : ObservableObject
{
    public string Label => $"{monkey.Name} / {fruit}";
    public bool Match => monkey.Fruit == fruit;
    public string Fill => Mark switch { "O" => "#97E1A8", "X" => "#FFA899", _ => "#FFF6DC" };

    [ObservableProperty, NotifyPropertyChangedFor(nameof(Fill))]
    public partial string Mark { get; set; } = "";

    [RelayCommand]
    private void Cycle() => Mark = Mark switch { "" => "X", "X" => "O", _ => "" };
}
