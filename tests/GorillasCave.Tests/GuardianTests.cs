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
    public void Case_accepts_only_the_unique_matches_and_resets()
    {
        var room = new LiarsViewModel();
        for (int i = 0; i < 9; i++) Assert.True(room.Advance());
        Assert.True(room.Mystery);
        room.CheckCaseCommand.Execute(null);
        Assert.False(room.Solved);

        // Values are indexed by kid (Ada, Bo, Cy). Each assignment uses every option once.
        int[][] options = [[0,1,2], [0,2,1], [1,0,2], [1,2,0], [2,0,1], [2,1,0]];
        var solution = Assert.Single(from items in options
                                     from places in options
                                     where places[Array.IndexOf(items, 2)] == 0 && items[0] != 0
                                        && items[2] == 1 && places[Array.IndexOf(items, 0)] != 2
                                     select (items, places));
        void Circle(int grid, int row, int column)
        {
            var cell = room.Grids[grid].Cells[row * 3 + column];
            cell.CycleCommand.Execute(null);
            Assert.Equal("X", cell.Mark);
            cell.CycleCommand.Execute(null);
        }
        for (int kid = 0; kid < 3; kid++)
        {
            Circle(0, kid, solution.items[kid]);
            Circle(1, solution.items[kid], solution.places[kid]);
            Circle(2, kid, solution.places[kid]);
        }
        var extra = room.Grids[0].Cells[0];
        Circle(0, 0, 0);
        room.CheckCaseCommand.Execute(null);
        Assert.False(room.Solved);
        extra.CycleCommand.Execute(null);
        room.CheckCaseCommand.Execute(null);
        Assert.True(room.Solved);
        Assert.False(room.Advance());
        room.Reset();
        Assert.False(room.Mystery);
        Assert.Equal(4, room.Doors.Count);
        Assert.All(room.Grids.SelectMany(g => g.Cells), c => Assert.Empty(c.Mark));
    }
}
