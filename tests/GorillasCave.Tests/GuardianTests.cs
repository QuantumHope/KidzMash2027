using GorillasCave.Rooms;

namespace GorillasCave.Tests;

public class GuardianTests
{
    [Fact]
    public void Crossing_out_is_reversible_and_does_not_choose_a_door()
    {
        var room = new LiarsViewModel();
        room.Advance();
        var door = room.Doors[2];
        door.ToggleCommand.Execute(null);
        Assert.True(door.Crossed);
        Assert.False(door.IsOpen);
        door.ToggleCommand.Execute(null);
        Assert.False(door.Crossed);
        door.ToggleCommand.Execute(null);
        room.Advance();
        room.OpenCommand.Execute(door);
        Assert.False(door.Crossed);
        Assert.True(door.IsOpen);
        room.Advance();
        Assert.Equal(6, room.Doors.Count);
        Assert.All(room.Doors, d => Assert.False(d.Crossed || d.IsOpen));
        room.Advance();
        room.Advance();
        Assert.False(room.CanChoose);
        room.Advance();
        Assert.True(room.CanChoose);
        Assert.Equal(4, Assert.Single(room.Doors, d => d.IsSafe).Number);
    }

    [Fact]
    public void Picture_clues_allow_exactly_one_assignment()
    {
        var puzzle = new BananaCase();
        var solution = Assert.Single(from a in puzzle.Fruits
                                     from b in puzzle.Fruits
                                     from c in puzzle.Fruits
                                     where a != b && b != c && a != c
                                     let picks = puzzle.Monkeys.Zip(new[] { a, b, c }).ToDictionary()
                                     where puzzle.Clues.All(clue => picks[clue.Suspect] != clue.Fruit)
                                     select picks);
        Assert.All(puzzle.Monkeys, monkey => Assert.Equal(monkey.Fruit, solution[monkey]));
        Assert.Equal("Coco", solution.Single(pair => pair.Value == "banana").Key.Name);
    }

    [Fact]
    public void Grid_allows_corrections_and_requires_all_three_matches()
    {
        var room = BananaRound();
        room.CheckCaseCommand.Execute(null);
        Assert.False(room.Solved);
        var wrong = room.Case.Cells[0];
        wrong.CycleCommand.Execute(null);
        Assert.Equal("X", wrong.Mark);
        wrong.CycleCommand.Execute(null);
        Assert.Equal("O", wrong.Mark);
        foreach (var cell in room.Case.Cells.Where(c => c.Match))
        {
            cell.CycleCommand.Execute(null);
            cell.CycleCommand.Execute(null);
        }
        room.CheckCaseCommand.Execute(null);
        Assert.False(room.Solved);
        wrong.CycleCommand.Execute(null);
        Assert.Empty(wrong.Mark);
        room.CheckCaseCommand.Execute(null);
        Assert.True(room.Solved);
        Assert.False(room.Advance());
        room.Reset();
        Assert.False(room.Mystery);
        Assert.False(room.Solved);
        Assert.All(room.Case.Cells, cell => Assert.Empty(cell.Mark));
    }

    [Fact]
    public void Clicker_reveals_the_grid_then_moves_on()
    {
        var room = BananaRound();
        Assert.True(room.Advance());
        Assert.True(room.Solved);
        Assert.All(room.Case.Cells, cell => Assert.Equal(cell.Match ? "O" : "X", cell.Mark));
        Assert.False(room.Advance());
    }

    private static LiarsViewModel BananaRound()
    {
        var room = new LiarsViewModel();
        for (int i = 0; i < 9; i++) Assert.True(room.Advance());
        Assert.True(room.Mystery);
        return room;
    }
}
