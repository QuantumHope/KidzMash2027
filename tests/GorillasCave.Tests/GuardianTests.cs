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
    public void Only_Bo_has_both_clues_and_wrong_guesses_allow_retries()
    {
        var room = DuckRound();
        var bo = Assert.Single(room.Kids, kid => kid.Matches);
        Assert.Equal("Bo", bo.Name);
        foreach (var kid in room.Kids.Where(k => k != bo))
        {
            room.PickKidCommand.Execute(kid);
            Assert.True(kid.Crossed);
            Assert.False(room.Solved);
        }
        room.PickKidCommand.Execute(bo);
        Assert.True(room.Solved);
        Assert.False(bo.Crossed);
        Assert.False(room.Advance());
        room.Reset();
        Assert.False(room.Mystery);
        Assert.False(room.Solved);
        Assert.All(room.Kids, kid => Assert.False(kid.Crossed));
    }

    [Fact]
    public void Clicker_reveals_the_duck_then_moves_on()
    {
        var room = DuckRound();
        Assert.True(room.Advance());
        Assert.True(room.Solved);
        Assert.Equal("Bo", Assert.Single(room.Kids, kid => !kid.Crossed).Name);
        Assert.False(room.Advance());
    }

    private static LiarsViewModel DuckRound()
    {
        var room = new LiarsViewModel();
        for (int i = 0; i < 9; i++) Assert.True(room.Advance());
        Assert.True(room.Mystery);
        return room;
    }
}
