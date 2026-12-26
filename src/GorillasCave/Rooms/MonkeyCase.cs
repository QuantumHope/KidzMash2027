using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GorillasCave.Rooms;

public sealed record Monkey(string Name, string Sprite, string Item);

public sealed record PictureClue(Monkey Suspect, string Item, bool Match = false)
{
    public string Label => $"{Suspect.Name} / {Item}: {(Match ? "yes" : "no")}";
}

public sealed class MonkeyCase
{
    public string Question { get; }
    public string Answer { get; }
    public string Reason { get; }
    public string Hint { get; }
    public string Joke { get; }
    public string Icon { get; }
    public string Rule { get; }
    public IReadOnlyList<Monkey> Monkeys { get; }
    public IReadOnlyList<string> Items { get; }
    public IReadOnlyList<PictureClue> Clues { get; }
    public IReadOnlyList<GridCell> Cells { get; }

    private MonkeyCase(string question, string answer, string reason, string hint, string joke,
        string icon, string rule, string[] items, string pip, string coco, string zig,
        Func<Monkey, Monkey, Monkey, PictureClue[]> clues)
    {
        Question = question;
        Answer = answer;
        Reason = reason;
        Hint = hint;
        Joke = joke;
        Icon = icon;
        Rule = rule;
        Items = items;
        Monkeys = [new("Pip", "pip", pip), new("Coco", "coco", coco), new("Zig", "zig", zig)];
        Clues = clues(Monkeys[0], Monkeys[1], Monkeys[2]);
        Cells = Monkeys.SelectMany(m => Items.Select(item => new GridCell(m, item,
            Clues.SingleOrDefault(c => c.Suspect == m && c.Item == item)))).ToArray();
    }

    public static MonkeyCase[] CreateCases() =>
    [
        new("Who ate King Banana's favorite bananas?", "Coco ate King Banana's favorite bananas!",
            "Only Zig could eat the apple.", "That leaves grapes for Pip and bananas for Coco.",
            "Coco! You left me the peels?!", "banana_gold", "One fruit\neach",
            ["apple", "banana", "grapes"], "grapes", "banana", "apple",
            (pip, coco, _) => [new(pip, "apple"), new(coco, "apple"), new(pip, "banana")]),

        new("Who took King Banana's treasure key?", "Pip took the treasure key!",
            "Coco has the potion. Zig has the star.", "Neither of them can have the key. That leaves Pip!",
            "Pip! My snacks are locked in there!", "key", "One item\neach",
            ["key", "star", "bottle"], "key", "bottle", "star",
            (_, coco, zig) => [new(coco, "bottle", true), new(zig, "key")]),

        new("Who brought a bat to King Banana's party?", "Zig brought the bat!",
            "Only Pip could bring the frog.", "Coco brought the spider. That leaves Zig with the bat!",
            "Who invited the party animal?", "bat", "One pet\neach",
            ["pet_spider", "frog", "bat"], "frog", "pet_spider", "bat",
            (_, coco, zig) => [new(zig, "frog"), new(coco, "bat"), new(coco, "frog")])
    ];
}

public sealed partial class GridCell(Monkey monkey, string item, PictureClue? clue) : ObservableObject
{
    public const string Yes = "✓";
    public string InitialMark => clue is null ? "" : clue.Match ? Yes : "X";
    public bool Editable => clue is null;
    public string Label => clue?.Label ?? $"{monkey.Name} / {item}";
    public Avalonia.Media.Color Ink => Avalonia.Media.Color.Parse(Mark == Yes ? "#14602A" : "#862219");
    public bool Match => monkey.Item == item;
    public string Fill => Mark switch { Yes => "#97E1A8", "X" => "#FFA899", _ => "#FFF6DC" };

    [ObservableProperty, NotifyPropertyChangedFor(nameof(Fill), nameof(Ink))]
    public partial string Mark { get; set; } = "";

    [RelayCommand]
    private void Cycle()
    {
        if (Editable) Mark = Mark switch { "" => "X", "X" => Yes, _ => "" };
    }
}
