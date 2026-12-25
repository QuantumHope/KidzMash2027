using GorillasCave.Rooms;
using GorillasCave.Show;

namespace GorillasCave.Tests;

public class ShowFlowTests
{
    [Fact]
    public void Two_guardians_goes_straight_to_the_deduction_walk_when_that_room_is_next()
    {
        var show = new ShowViewModel([new("liars", "Two Guardians", true), new("deduction", "Deduction at Work", true)])
            { AnimateWalks = false };
        show.JumpToRoom(0);
        var stage = show.Stage(0);
        for (int i = 0; i < 30 && show.Current == stage; i++)
        {
            show.Next();
            Assert.Null(stage.Careers);
        }
        Assert.Equal(1, Assert.IsType<WalkViewModel>(show.Current).Index);
    }

    [Fact]
    public void Gorilla_challenges_follow_the_destination_even_when_reordered_or_skipped()
    {
        var show = new ShowViewModel(RoomCatalog.DefaultRooms.Reverse().ToList()) { AnimateWalks = false };
        var challenges = new HashSet<string>();
        for (int i = 0; i < show.Rooms.Count; i++)
        {
            show.WalkTo(i);
            var walk = Assert.IsType<WalkViewModel>(show.Current);
            walk.Progress = 0;
            var challenge = walk.Challenge;
            Assert.True(challenges.Add(challenge));
            if (show.Rooms[i].Id == "treasure") Assert.Contains("keys", challenge);

            show.Next();
            Assert.Same(walk, show.Current);
            Assert.True(walk.IsDone);
            Assert.Equal(challenge, walk.Challenge);
        }
    }

    [Theory]
    [InlineData("potions")]
    [InlineData("liars")]
    [InlineData("machines")]
    [InlineData("doors")]
    [InlineData("golem")]
    [InlineData("morality")]
    [InlineData("bigask")]
    [InlineData("blocks")]
    public void Puzzle_ends_with_one_career_page_then_learn_more(string id)
    {
        var show = new ShowViewModel([new RoomInfo(id, id, true)]);
        show.JumpToRoom(0);
        var stage = show.Stage(0);
        void FinishPuzzle()
        {
            for (int i = 0; i < 60 && stage.ShowingRoom; i++)
            {
                if (stage.Room is GorillasCave.Rooms.DoorsViewModel { IsChoosing: true } doors)
                    doors.PickCommand.Execute(doors.Doors[0]);
                else show.Next();
            }
            Assert.Same(stage, show.Current);
            Assert.Equal(4, Assert.IsType<CareerPage>(stage.Content).Jobs.Length);
        }

        FinishPuzzle();
        show.ResetRoom();
        Assert.Same(stage.Room, stage.Content);
        FinishPuzzle();
        show.Back();
        Assert.Same(stage.Room, stage.Content);
        show.Next();
        Assert.IsType<CareerPage>(stage.Content);
        show.Next();
        var finale = Assert.IsType<FinaleViewModel>(show.Current);
        Assert.False(finale.Learning);
        show.Next();
        Assert.True(finale.Learning);
        show.Back();
        Assert.False(finale.Learning);
        show.Next();
        finale.RestartCommand.Execute(null);
        Assert.IsType<TitleViewModel>(show.Current);
        Assert.True(stage.ShowingRoom);
    }

    [Fact]
    public void Three_keys_follow_their_puzzles_even_out_of_order_and_survive_a_map_visit()
    {
        var show = new ShowViewModel([
            new("golem", "Golem", true), new("machines", "Robot", true),
            new("potions", "Potions", true), new("treasure", "Vault", true)]);
        var vault = Assert.IsType<TreasureViewModel>(show.Rooms[3]);
        LessonIdea[] order = [LessonIdea.Safety, LessonIdea.Debug, LessonIdea.Test];
        for (int i = 0; i < order.Length; i++)
        {
            show.JumpToRoom(i);
            var stage = show.Stage(i);
            for (int n = 0; n < 60 && stage.ShowingRoom; n++) show.Next();
            Assert.NotNull(stage.Award);
            Assert.True(vault.Keys.Single(k => k.Idea == order[i]).Token.Collected);
            Assert.Equal(i + 1, show.Keys.Count(k => k.Collected));
            show.Back();
            show.Next();
            Assert.Null(stage.Award);
            show.OpenMap();
        }
        Assert.Equal(0, vault.KeysFound);
        show.Restart();
        Assert.All(show.Keys, k => Assert.False(k.Collected));
    }

    [Fact]
    public void Vault_recovers_skipped_keys_and_wrong_votes_do_not_open_locks()
    {
        var show = new ShowViewModel([new("potions", "Potions", true), new("treasure", "Vault", true)]);
        show.JumpToRoom(0);
        show.LeaveRoom();
        Assert.All(show.Keys, k => Assert.False(k.Collected));
        show.JumpToRoom(1);
        var vault = Assert.IsType<TreasureViewModel>(show.Rooms[1]);
        for (int i = 0; i < 3; i++)
        {
            if (i == 1)
            {
                vault.Robot.RunCommand.Execute(null);
                while (vault.Robot.Running) vault.Robot.Tick();
                Assert.False(vault.Robot.Solved);
                vault.Robot.ChangeCountCommand.Execute(null);
                vault.Robot.ChangeStrideCommand.Execute(null);
                vault.Robot.RunCommand.Execute(null);
                while (vault.Robot.Running) vault.Robot.Tick();
                Assert.True(vault.Robot.Solved);
                show.Next();
            }
            else
            {
                if (i == 0)
                {
                    for (int sample = 0; sample < 3; sample++) show.Next();
                    Assert.Equal("A    7 sparks", vault.MeterA);
                    Assert.Equal("B    11 sparks", vault.MeterB);
                }
                vault.FirstCommand.Execute(null);
                Assert.True(vault.Asking);
                Assert.Equal(i, vault.KeysFound);
                vault.SecondCommand.Execute(null);
                vault.SecondCommand.Execute(null);
            }
            Assert.False(vault.Asking);
            Assert.Equal(i + 1, vault.KeysFound);
            Assert.False(vault.IsOpen);
            show.Next();
        }
        Assert.True(vault.IsOpen);
        Assert.All(show.Keys, k => Assert.True(k.Collected));
        show.ResetRoom();
        Assert.Equal(0, vault.KeysFound);
        Assert.All(show.Keys, k => Assert.True(k.Collected));
    }

    [Fact]
    public void Prediction_stays_through_reveal_then_clears_for_the_next_mission()
    {
        var room = new PotionsViewModel();
        room.Bags[0].Draw();
        Assert.Null(room.Poll);
        room.Bags[1].Draw();
        room.Poll!.Choose("Bag 2");
        room.RevealCommand.Execute(null);
        Assert.Equal("Bag 2", room.Poll.Choice);
        Assert.False(room.Poll.HasButtons);
        room.Advance();
        Assert.Null(room.Poll);
        for (int i = 0; i < 9; i++) room.Advance();
        Assert.True(room.Revealed);
        Assert.Null(room.Poll);
    }

    [Fact]
    public void Automatic_guardian_solution_does_not_claim_the_audience_voted()
    {
        var room = new LiarsViewModel();
        room.Advance();
        room.Advance();
        Assert.True(room.HasBallot);
        room.Advance();
        Assert.Null(room.Poll);
    }

    private static ShowViewModel TwoRoomShow() =>
        new([new RoomInfo("potions", "Poison Potions", true), new RoomInfo("golem", "Password Golem", true)]) { AnimateWalks = false };

    [Fact]
    public void Enter_the_cave_opens_the_full_danger_preview()
    {
        var show = new ShowViewModel(RoomCatalog.DefaultRooms.Where(room => room.Enabled).ToList());
        var title = Assert.IsType<TitleViewModel>(show.Current);
        title.StartCommand.Execute(null);

        var stage = Assert.IsType<RoomStageViewModel>(show.Current);
        var entrance = Assert.IsType<EntranceViewModel>(stage.Room);
        Assert.True(entrance.IsWalking);
        Assert.Equal(-270, entrance.HeroesLeft);
        Assert.Equal("gorilla_down", entrance.GorillaSprite);
        entrance.UpdateEntrance(1350);
        Assert.InRange(entrance.HeroesLeft, 0, 439);
        entrance.UpdateEntrance(2700);
        Assert.False(entrance.IsWalking);
        Assert.Equal(440, entrance.HeroesLeft);
        Assert.Equal("gorilla_a", entrance.GorillaSprite);
        entrance.UpdateEntrance(3300);
        Assert.Equal("gorilla_laugh", entrance.GorillaSprite);
        Assert.True(entrance.GorillaTop < 455);
        Assert.DoesNotContain("Yikes!", entrance.Headline);
        entrance.UpdateEntrance(4050);
        Assert.False(entrance.IsRevealing);
        Assert.Equal("Yikes! That's a lot of danger.", entrance.Headline);
        Assert.True(entrance.AllRevealed);
        show.Next();
        var walk = Assert.IsType<WalkViewModel>(show.Current);
        Assert.Equal("LEVEL 1 OF 9", walk.LevelText);
        Assert.Equal("Poison Potions", walk.RoomName);
        Assert.False(stage.ShowContinue);
        Assert.Equal("CAVE ENTRANCE", stage.LevelLabel);
        Assert.Equal(0, show.CompletedCount);

        show.OpenMap();
        var map = Assert.IsType<MapViewModel>(show.Current);
        Assert.Equal("INTRO", map.Nodes[0].NumberText);
        Assert.Equal("1", map.Nodes[1].NumberText);
        Assert.Equal("Enter level 1", map.EnterText);
        Assert.StartsWith("Nine levels", map.Subtitle);
        show.JumpToLevel(1);
        var first = Assert.IsType<RoomStageViewModel>(show.Current);
        Assert.True(first.ShowContinue);
        Assert.Equal("LEVEL 1 · POISON POTIONS", first.LevelLabel);
        Assert.Equal("On to level 2", first.ContinueText);
    }

    [Fact]
    public void Without_an_entrance_next_walks_to_the_first_room()
    {
        var show = TwoRoomShow();
        Assert.IsType<TitleViewModel>(show.Current);

        show.Next();
        Assert.Equal("LEVEL 1 OF 2", Assert.IsType<WalkViewModel>(show.Current).LevelText);
        show.JumpToLevel(1);
        Assert.Same(show.Stage(0), show.Current);
    }

    [Fact]
    public void From_the_map_you_walk_to_the_first_room_then_go_in()
    {
        var show = TwoRoomShow();
        show.GoTo(1);

        show.Next();
        var walk = Assert.IsType<WalkViewModel>(show.Current);
        Assert.Equal(0, walk.Index);

        show.Next();
        var stage = Assert.IsType<RoomStageViewModel>(show.Current);
        Assert.Equal(0, stage.Index);
    }

    [Fact]
    public void Leaving_the_last_room_reaches_the_finale()
    {
        var show = TwoRoomShow();
        show.JumpToRoom(1);

        show.LeaveRoom();

        Assert.IsType<FinaleViewModel>(show.Current);
        Assert.True(show.IsDone(1));
    }

    [Fact]
    public void Finished_rooms_are_skipped_on_the_map()
    {
        var show = TwoRoomShow();
        show.JumpToRoom(0);
        show.LeaveRoom();

        Assert.Equal(1, show.NextRoomIndex);
        Assert.Equal(1, show.CompletedCount);
    }

    [Fact]
    public void Restart_clears_progress_and_goes_back_to_the_title()
    {
        var show = TwoRoomShow();
        show.JumpToRoom(0);
        show.LeaveRoom();

        show.Restart();

        Assert.IsType<TitleViewModel>(show.Current);
        Assert.Equal(0, show.CompletedCount);
    }

    [Fact]
    public void Back_from_the_map_returns_to_the_title()
    {
        var show = TwoRoomShow();
        show.GoTo(1);

        show.Back();

        Assert.IsType<TitleViewModel>(show.Current);
    }

    [Fact]
    public void Every_room_in_the_catalog_can_be_built()
    {
        int level = 1;
        foreach (var info in RoomCatalog.DefaultRooms)
            Assert.NotNull(RoomCatalog.Create(info, level++));
    }
}

public class SpriteFileTests
{
    public static TheoryData<string> SpriteFiles()
    {
        var data = new TheoryData<string>();
        foreach (var file in Directory.GetFiles(SpriteFolder(), "*.px")) data.Add(Path.GetFileName(file));
        return data;
    }

    [Theory]
    [MemberData(nameof(SpriteFiles))]
    public void Every_sprite_file_parses(string file)
    {
        var sprite = Pixel.PixelSprite.Parse(file, File.ReadAllText(Path.Combine(SpriteFolder(), file)));

        Assert.True(sprite.Width > 0 && sprite.Height > 0);
        foreach (var row in sprite.Rows)
            foreach (char c in row)
                Assert.True(c == '.' || sprite.Palette.ContainsKey(c), $"{file} uses '{c}', which isn't in its palette.");
    }

    private static string SpriteFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "GorillasCave.slnx"))) dir = dir.Parent;
        return Path.Combine(dir!.FullName, "src", "GorillasCave", "Assets", "Sprites");
    }
}
