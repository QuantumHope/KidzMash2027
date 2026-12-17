using GorillasCave.Show;

namespace GorillasCave.Tests;

public class RoomConfigTests
{
    [Fact]
    public void Rooms_play_in_the_order_the_file_lists_them()
    {
        var problems = new List<string>();
        var rooms = RoomConfig.Parse("""{ "rooms": [ { "id": "golem" }, { "id": "potions" } ] }""", problems);

        Assert.Equal(["golem", "potions"], rooms.Select(r => r.Id));
        Assert.Empty(problems);
    }

    [Fact]
    public void Switched_off_rooms_are_left_out()
    {
        var problems = new List<string>();
        var rooms = RoomConfig.Parse("""{ "rooms": [ { "id": "doors", "enabled": false }, { "id": "liars" } ] }""", problems);

        Assert.Equal(["liars"], rooms.Select(r => r.Id));
    }

    [Fact]
    public void On_false_switches_a_room_off_too()
    {
        var rooms = RoomConfig.Parse("""{ "rooms": [ { "id": "bigask", "on": false }, { "id": "golem", "on": true } ] }""", []);

        Assert.Equal(["golem"], rooms.Select(r => r.Id));
    }

    [Fact]
    public void A_custom_name_replaces_the_built_in_one()
    {
        var rooms = RoomConfig.Parse("""{ "rooms": [ { "id": "potions", "name": "Potion Lab" } ] }""", []);

        Assert.Equal("Potion Lab", rooms.Single().Name);
    }

    [Fact]
    public void Unknown_and_repeated_rooms_are_skipped_with_a_warning()
    {
        var problems = new List<string>();
        var rooms = RoomConfig.Parse("""{ "rooms": [ { "id": "dragons" }, { "id": "golem" }, { "id": "GOLEM" } ] }""", problems);

        Assert.Equal(["golem"], rooms.Select(r => r.Id));
        Assert.Equal(2, problems.Count);
    }

    [Fact]
    public void Comments_and_trailing_commas_are_allowed()
    {
        var rooms = RoomConfig.Parse("""
            {
              // the first room
              "rooms": [ { "id": "machines" }, ],
            }
            """, []);

        Assert.Equal("machines", rooms.Single().Id);
    }

    [Fact]
    public void A_missing_file_falls_back_to_the_built_in_order()
    {
        var rooms = RoomConfig.Load(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json"), out var warnings);

        Assert.Equal(RoomCatalog.DefaultRooms.Where(r => r.Enabled).Select(r => r.Id), rooms.Select(r => r.Id));
        Assert.Single(warnings);
    }

    [Fact]
    public void A_broken_file_falls_back_instead_of_crashing()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        File.WriteAllText(path, "{ this is not json");
        try
        {
            var rooms = RoomConfig.Load(path, out var warnings);

            Assert.NotEmpty(rooms);
            Assert.Single(warnings);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void The_shipped_rooms_file_names_only_real_rooms()
    {
        var path = Path.Combine(AppContext.BaseDirectory, RoomConfig.FileName);
        var rooms = RoomConfig.Load(path, out var warnings);

        Assert.Empty(warnings);
        Assert.Equal(6, rooms.Count);
    }
}
