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

    [Theory]
    [InlineData(0, "banana", "Coco")]
    [InlineData(1, "key", "Pip")]
    [InlineData(2, "bat", "Zig")]
    public void Picture_clues_allow_exactly_one_assignment(int index, string target, string suspect)
    {
        var puzzle = MonkeyCase.CreateCases()[index];
        var solution = Assert.Single(from a in puzzle.Items
                                     from b in puzzle.Items
                                     from c in puzzle.Items
                                     where a != b && b != c && a != c
                                     let picks = puzzle.Monkeys.Zip(new[] { a, b, c }).ToDictionary()
                                     where puzzle.Clues.All(clue => (picks[clue.Suspect] == clue.Item) == clue.Match)
                                     select picks);
        Assert.All(puzzle.Monkeys, monkey => Assert.Equal(monkey.Item, solution[monkey]));
        Assert.Equal(suspect, solution.Single(pair => pair.Value == target).Key.Name);
    }

    [Fact]
    public void Banana_grid_starts_with_all_three_exclusions_and_can_be_completed_by_row()
    {
        var room = BananaRound();
        var cells = room.Case.Cells;
        Assert.Equal(new[] { "X", "X", "", "X", "", "", "", "", "" }, cells.Select(c => c.Mark));
        foreach (int i in new[] { 2, 4, 6 })
        {
            cells[i].CycleCommand.Execute(null);
            cells[i].CycleCommand.Execute(null);
            Assert.Equal("✓", cells[i].Mark);
        }
        room.CheckCaseCommand.Execute(null);
        Assert.True(room.Solved);
        Assert.Equal(new[] { "X", "X", "✓", "X", "✓", "X", "✓", "X", "X" }, cells.Select(c => c.Mark));
    }

    [Fact]
    public void Grid_allows_corrections_and_requires_all_three_matches()
    {
        var room = BananaRound();
        room.CheckCaseCommand.Execute(null);
        Assert.False(room.Solved);
        var wrong = room.Case.Cells[5];
        wrong.CycleCommand.Execute(null);
        Assert.Equal("X", wrong.Mark);
        wrong.CycleCommand.Execute(null);
        Assert.Equal(GridCell.Yes, wrong.Mark);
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
        Assert.True(room.Advance());
        Assert.Contains("key", room.Prompt);
        room.Reset();
        Assert.False(room.Mystery);
        Assert.False(room.Solved);
        Assert.All(room.Case.Cells, cell => Assert.Empty(cell.Mark));
    }

    [Fact]
    public void Clicker_reveals_the_grid_then_moves_on()
    {
        var room = BananaRound();
        foreach (string target in new[] { "bananas", "key", "bat" })
        {
            Assert.Contains(target, room.Prompt);
            Assert.False(room.Solved);
            Assert.Equal(room.Case.Clues.Count, room.Case.Cells.Count(c => !c.Editable));
            foreach (var cell in room.Case.Cells)
            {
                if (cell.Editable) Assert.Empty(cell.Mark);
                else
                {
                    cell.CycleCommand.Execute(null);
                    Assert.Equal(cell.Match ? GridCell.Yes : "X", cell.Mark);
                }
            }
            Assert.True(room.Advance());
            Assert.True(room.Solved);
            Assert.All(room.Case.Cells, cell => Assert.Equal(cell.Match ? GridCell.Yes : "X", cell.Mark));
            Assert.Equal(target != "bat", room.Advance());
        }
    }

    private static LiarsViewModel BananaRound()
    {
        var room = new LiarsViewModel();
        for (int i = 0; i < 9; i++) Assert.True(room.Advance());
        Assert.True(room.Mystery);
        return room;
    }
}
