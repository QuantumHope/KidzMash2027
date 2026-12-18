using GorillasCave.Rooms;
using GorillasCave.Rooms.Logic;
using GorillasCave.Show;

namespace GorillasCave.Tests;

public class RoomTests
{
    /// <summary>Presses Next until the room says it's finished. A room that never finishes would leave the presenter stuck.</summary>
    private static int PressNextUntilDone(RoomViewModel room, int limit = 40)
    {
        for (int presses = 1; presses <= limit; presses++)
            if (!room.Advance()) return presses;
        throw new Xunit.Sdk.XunitException($"{room.GetType().Name} still wasn't finished after {limit} presses of Next.");
    }

    public static TheoryData<string> AllRooms() => ["entrance", "potions", "liars", "machines", "doors", "golem", "morality", "bigask", "treasure"];

    [Theory]
    [MemberData(nameof(AllRooms))]
    public void Next_alone_gets_through_every_room(string id)
    {
        var room = RoomCatalog.Create(new RoomInfo(id, id, true), 1);
        PressNextUntilDone(room);
    }

    [Fact]
    public void Broken_machine_finishes_when_peel_is_moved_to_the_very_top()
    {
        var room = new MachinesViewModel();
        room.Advance(); // start the first run
        room.Advance(); // finish it
        var peel = room.Lines.First(l => l.Step == SandwichStep.PeelBanana);
        room.SelectCommand.Execute(peel);
        room.MoveUpCommand.Execute(null);
        room.MoveUpCommand.Execute(null);

        Assert.Equal(SandwichStep.PeelBanana, room.Lines[0].Step);
        Assert.True(room.IsFixed);
        PressNextUntilDone(room);
    }

    [Fact]
    public void Broken_machine_finishes_after_an_unhelpful_shuffle()
    {
        var room = new MachinesViewModel();
        var banana = room.Lines.First(l => l.Step == SandwichStep.PutBananaOnBread);
        room.SelectCommand.Execute(banana);
        room.MoveUpCommand.Execute(null);

        PressNextUntilDone(room);
        Assert.Equal("sandwich", room.OutputSprite);
    }

    [Fact]
    public void Guessing_the_password_opens_the_golem_door()
    {
        var room = new GolemViewModel();
        room.AskCommand.Execute("bananas");

        Assert.True(room.DoorOpen);
    }

    [Fact]
    public void After_the_wrong_guardian_door_Next_moves_on_without_changing_the_scene()
    {
        var room = new LiarsViewModel();
        room.OpenRightCommand.Execute(null);
        var prompt = room.Prompt;

        Assert.False(room.Advance());
        Assert.Equal(prompt, room.Prompt);
        Assert.False(room.OpenLeftCommand.CanExecute(null));
    }
}
