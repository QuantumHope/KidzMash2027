using Avalonia.Input;
using GorillasCave.Audio;
using GorillasCave.Controls;
using GorillasCave.Rooms;
using GorillasCave.Show;
using GorillasCave.Rooms.Logic;

namespace GorillasCave.Tests;

/// <summary>Writes down every sound instead of playing it.</summary>
internal sealed class RecordingPlayer : ISoundPlayer
{
    public List<Cue> Played { get; } = [];
    public bool Muted { get; set; }
    public double Volume { get; set; } = 0.6;
    public bool HasOutput { get; set; } = true;
    public void Play(Cue cue) => Played.Add(cue);
}

public class ShowSoundTests
{
    private static (ShowViewModel Show, RecordingPlayer Sound) ShowWith(params string[] ids)
    {
        var sound = new RecordingPlayer();
        var show = new ShowViewModel(ids.Select(id => new RoomInfo(id, RoomCatalog.DefaultName(id), true)).ToList(), sound: sound)
        {
            AnimateWalks = false,
        };
        show.JumpToRoom(0); // rooms only make sound while they're on screen
        return (show, sound);
    }

    [Fact]
    public void Siren_marks_each_violation_once_and_skips_do_not_stack_sounds()
    {
        var (show, sound) = ShowWith("morality");
        var room = (MoralityViewModel)show.Rooms[0];
        room.Advance();
        for (int i = 0; i < 600 && room.Running; i++) room.Tick();
        // Two red lights, one stop sign and two collisions before the shortcut.
        Assert.Equal(5, sound.Played.Count(c => c == Cue.Siren));
        Assert.Single(sound.Played, c => c == Cue.WrongWay);

        sound.Played.Clear();
        room.RunRobotCommand.Execute(null);
        room.Advance();
        Assert.Single(sound.Played, c => c == Cue.WrongWay);
        Assert.DoesNotContain(Cue.Siren, sound.Played);

        sound.Played.Clear();
        foreach (var rule in room.Available.Where(b => b.Rule != DrivingRule.SpeedOnYellow).ToArray()) room.Toggle(rule);
        room.Advance();
        for (int i = 0; i < 600 && room.Running; i++) room.Tick();
        Assert.Contains(Cue.CarRadio, sound.Played);
        Assert.DoesNotContain(Cue.Siren, sound.Played);
        Assert.Contains(Cue.Cheer, sound.Played);
    }

    [Theory]
    [InlineData(DrivingRule.Barriers, Cue.WrongWay)]
    [InlineData(DrivingRule.OneWay, Cue.Crash)]
    [InlineData(DrivingRule.OneWay | DrivingRule.Barriers, Cue.Cheer)]
    public void School_shortcuts_change_the_route_and_warn_once(DrivingRule directions, Cue expected)
    {
        var (show, sound) = ShowWith("morality");
        var room = (MoralityViewModel)show.Rooms[0];
        var rules = DrivingRule.Red | DrivingRule.Stop | DrivingRule.Clear | directions;
        foreach (var block in room.Available.Where(b => rules.HasFlag(b.Rule)).ToArray()) room.Toggle(block);
        room.Advance();
        var drive = room.Drive;
        for (int i = 0; i < 650 && room.Running; i++) room.Tick();
        Assert.True(drive.Arrived);
        Assert.Equal((515, 225), (drive.Car.X, drive.Car.Y));
        Assert.Equal(expected == Cue.Cheer, drive.Safe);
        Assert.Equal(expected == Cue.Crash, drive.HitBarrier);
        Assert.Equal(expected == Cue.WrongWay, drive.WentWrongWay);
        Assert.Equal(expected, Assert.Single(sound.Played, c => c is Cue.WrongWay or Cue.Crash or Cue.Siren or Cue.Cheer));

        sound.Played.Clear();
        room.RunRobotCommand.Execute(null);
        room.Advance();
        Assert.Equal(expected, sound.Played.Last());
    }

    [Fact]
    public void Guardians_show_the_intersection_only_after_the_vote_and_save_the_joke_for_a_win()
    {
        var (show, sound) = ShowWith("liars");
        sound.Muted = true;
        var stage = show.Stage(0);
        var room = (LiarsViewModel)stage.Room;
        for (int i = 0; i < room.Doors.Count; i++)
        {
            show.ResetRoom();
            room.Advance();
            room.Advance();
            Assert.Null(stage.Quip);
            Assert.All(room.Doors, d => Assert.False(d.ShowMatches));
            var pick = room.Doors[i];
            room.OpenCommand.Execute(pick);
            Assert.All(room.Doors, d => Assert.True(d.ShowMatches));
            Assert.Equal(3, Assert.Single(room.Doors, d => d.HasStar && !d.OnEnd).Number);
            Assert.Equal(pick.Number == 3, stage.Quip != null);
        }
    }

    [Fact]
    public void Sandwich_joke_waits_for_the_last_step_and_clears_on_rewind()
    {
        var (show, _) = ShowWith("machines");
        var stage = show.Stage(0);
        var room = (MachinesViewModel)stage.Room;
        room.MoveTo(room.Lines[4], 3);
        for (int i = 0; i < room.Lines.Count; i++)
        {
            Assert.Null(stage.Quip);
            room.Advance();
        }
        Assert.NotNull(stage.Quip);
        Assert.NotEmpty(room.Hint);
        room.StepBackCommand.Execute(null);
        Assert.Null(stage.Quip);
    }

    [Fact]
    public void Potion_reaction_matches_the_drawn_color()
    {
        var (show, sound) = ShowWith("potions");
        var room = (PotionsViewModel)show.Rooms[0];
        var stage = show.Stage(0);

        var bag = room.Bags[0];
        bag.Draw();
        bool blue = bag.LastColor == PotionsViewModel.Blue;
        Assert.Equal(blue ? Cue.Cheer : Cue.Oops, sound.Played[^1]);
        Assert.Equal(blue ? GorillaMood.Cheer : GorillaMood.Oops, stage.Mood);
        Assert.Equal(1, stage.MoodStamp);
        Assert.Null(stage.Quip);
        Assert.Equal(new[] { "Red by 4!", "Blue by 16!" }, room.Bags.Select(c => c.MarginText));
    }

    [Fact]
    public void Every_room_ends_its_lesson_with_the_big_idea_sound()
    {
        foreach (var id in new[] { "potions", "machines", "doors", "golem", "morality", "bigask" })
        {
            var (show, sound) = ShowWith(id);
            var room = show.Rooms[0];
            while (room.Advance())
            {
                if (room is DoorsViewModel { IsChoosing: true } doors)
                    doors.PickCommand.Execute(doors.Doors[0]);
            }

            Assert.Contains(Cue.Idea, sound.Played);
        }
    }

    [Fact]
    public void Quiet_sounds_leave_the_gorilla_alone()
    {
        Assert.Equal(GorillaMood.Idle, RoomStageViewModel.MoodFor(Cue.Blip));
        Assert.Equal(GorillaMood.Idle, RoomStageViewModel.MoodFor(Cue.Rumble));
        Assert.Equal(GorillaMood.Cheer, RoomStageViewModel.MoodFor(Cue.Treasure));
    }

    [Fact]
    public void Walking_makes_footsteps_and_a_hiccup_gives_one_step_not_a_drum_roll()
    {
        var sound = new RecordingPlayer();
        var show = new ShowViewModel([new RoomInfo("potions", "Poison Potions", true)], sound: sound);
        Assert.True(new WalkViewModel(show, 0, animate: false).IsDone);

        var live = new WalkViewModel(show, 0, animate: true);
        live.Stop();
        sound.Played.Clear();
        live.Tick(WalkViewModel.StepEvery * 3 + 0.01);
        Assert.Equal(1, sound.Played.Count(c => c == Cue.Step)); // jumped ahead: one step, not three

        live.Tick(WalkViewModel.StepEvery * 4 + 0.01);
        Assert.Equal(2, sound.Played.Count(c => c == Cue.Step));

        live.Tick(WalkViewModel.Duration);
        Assert.True(live.IsDone);
    }

    [Fact]
    public void The_finale_cheers()
    {
        var (show, sound) = ShowWith("potions");
        show.JumpToRoom(0);
        show.LeaveRoom();

        Assert.IsType<FinaleViewModel>(show.Current);
        Assert.Contains(Cue.Cheer, sound.Played);
    }

    [Fact]
    public void A_room_left_mid_reveal_finishes_quietly()
    {
        var (show, sound) = ShowWith("potions", "liars");
        var room = (PotionsViewModel)show.Rooms[0];
        show.OpenMap();
        sound.Played.Clear();

        room.Bags[0].Draw();

        Assert.Empty(sound.Played);
        Assert.Equal(GorillaMood.Idle, show.Stage(0).Mood);
    }

    [Fact]
    public void Leaving_a_room_calms_the_gorilla_so_coming_back_doesnt_replay_the_cheer()
    {
        var (show, _) = ShowWith("potions", "liars");
        var room = (PotionsViewModel)show.Rooms[0];
        room.Bags[0].Draw();
        Assert.NotEqual(GorillaMood.Idle, show.Stage(0).Mood);

        show.JumpToRoom(1);
        show.JumpToRoom(0);

        Assert.Equal(GorillaMood.Idle, show.Stage(0).Mood);
    }

    [Fact]
    public void The_finale_doesnt_cheer_over_the_treasure_fanfare()
    {
        var (show, sound) = ShowWith("treasure");
        while (show.Rooms[0].Advance()) { }
        Assert.Equal(Cue.Treasure, sound.Played[^1]);

        show.Next();

        Assert.IsType<FinaleViewModel>(show.Current);
        Assert.Equal(Cue.Treasure, sound.Played[^1]);
    }

    [Fact]
    public void S_says_so_when_there_are_no_speakers()
    {
        var (show, sound) = ShowWith("potions");
        sound.HasOutput = false;

        show.ToggleSound();
        Assert.Equal(ShowViewModel.NoSpeakers, show.Toast);
        show.ChangeVolume(1);
        Assert.Equal(ShowViewModel.NoSpeakers, show.Toast);
    }

    [Fact]
    public void S_mutes_and_unmutes_with_a_note_on_screen()
    {
        var (show, sound) = ShowWith("potions");

        show.ToggleSound();
        Assert.True(sound.Muted);
        Assert.Equal("Sound off", show.Toast);

        show.ToggleSound();
        Assert.False(sound.Muted);
        Assert.Equal("Sound on · 60%", show.Toast);
    }

    [Fact]
    public void Volume_steps_by_ten_and_turning_up_unmutes()
    {
        var (show, sound) = ShowWith("potions");
        sound.Muted = true;

        show.ChangeVolume(1);
        Assert.False(sound.Muted);
        Assert.Equal(0.7, sound.Volume, 3);
        Assert.Equal("Volume 70%", show.Toast);

        for (int i = 0; i < 20; i++) show.ChangeVolume(-1);
        Assert.Equal(0, sound.Volume, 3);
    }
}

public class PresenterKeyTests
{
    [Theory]
    [InlineData(Key.Escape)]
    [InlineData(Key.B)]
    [InlineData(Key.OemPeriod)]
    [InlineData(Key.F5)]
    public void Clicker_keys_never_leave_full_screen_or_go_back(Key key)
    {
        var action = PresenterKeys.Map(key, typing: false).Action;

        Assert.NotEqual(PresenterAction.ToggleFullScreen, action);
        Assert.NotEqual(PresenterAction.Back, action);
        Assert.NotEqual(PresenterAction.None, action); // swallowed, so nothing else can act on it either
    }

    [Fact]
    public void Escape_only_dismisses()
    {
        Assert.Equal(PresenterAction.Dismiss, PresenterKeys.Map(Key.Escape, false).Action);
        Assert.Equal(PresenterAction.Dismiss, PresenterKeys.Map(Key.Escape, true).Action);
    }

    [Theory]
    [InlineData(Key.Right, PresenterAction.Next)]
    [InlineData(Key.PageDown, PresenterAction.Next)]
    [InlineData(Key.Left, PresenterAction.Back)]
    [InlineData(Key.PageUp, PresenterAction.Back)]
    [InlineData(Key.F11, PresenterAction.ToggleFullScreen)]
    [InlineData(Key.F, PresenterAction.ToggleFullScreen)]
    [InlineData(Key.S, PresenterAction.ToggleSound)]
    [InlineData(Key.OemMinus, PresenterAction.VolumeDown)]
    [InlineData(Key.OemPlus, PresenterAction.VolumeUp)]
    [InlineData(Key.M, PresenterAction.Map)]
    public void Presenter_keys_do_their_job(Key key, PresenterAction expected) =>
        Assert.Equal(expected, PresenterKeys.Map(key, typing: false).Action);

    [Theory]
    [InlineData(Key.B)]
    [InlineData(Key.S)]
    [InlineData(Key.OemPeriod)]
    [InlineData(Key.Space)]
    [InlineData(Key.D3)]
    public void Typing_in_the_golem_room_still_types(Key key) =>
        Assert.Equal(PresenterAction.None, PresenterKeys.Map(key, typing: true).Action);

    [Fact]
    public void Number_keys_jump_to_that_level()
    {
        Assert.Equal(new PresenterKeys.Command(PresenterAction.JumpToLevel, 3), PresenterKeys.Map(Key.D3, false));
        Assert.Equal(new PresenterKeys.Command(PresenterAction.JumpToLevel, 1), PresenterKeys.Map(Key.NumPad1, false));
    }
}

public class GorillaMotionTests
{
    [Fact]
    public void A_cheer_hops_up_and_lands()
    {
        Assert.Equal((0d, 0d), GorillaMotion.Offset(GorillaMood.Cheer, 0));
        Assert.True(GorillaMotion.Offset(GorillaMood.Cheer, GorillaMotion.CheerSeconds / 6).Y < -5);
        Assert.Equal((0d, 0d), GorillaMotion.Offset(GorillaMood.Cheer, GorillaMotion.CheerSeconds + 0.01));
        Assert.True(GorillaMotion.ShowsStars(GorillaMood.Cheer, 0.5));
    }

    [Fact]
    public void An_oops_shakes_sideways_and_settles()
    {
        var mid = GorillaMotion.Offset(GorillaMood.Oops, 0.03);
        Assert.NotEqual(0, mid.X);
        Assert.Equal(0, mid.Y);
        Assert.Equal((0d, 0d), GorillaMotion.Offset(GorillaMood.Oops, GorillaMotion.OopsSeconds));
        Assert.False(GorillaMotion.ShowsStars(GorillaMood.Oops, 0.1));
    }

    [Fact]
    public void Idle_breathing_is_one_pixel_at_most()
    {
        for (int frame = 0; frame < 16; frame++)
            Assert.InRange(GorillaMotion.IdleBob(frame), -1, 0);
    }
}

public class EntranceAndTreasureTests
{
    [Fact]
    public void The_entrance_announces_the_rooms_that_are_on_in_show_order()
    {
        var show = new ShowViewModel(
        [
            new RoomInfo("entrance", "Cave Entrance", true),
            new RoomInfo("golem", "Password Golem", true),
            new RoomInfo("potions", "Poison Potions", true),
            new RoomInfo("treasure", "Treasure Room", true),
        ]);
        var entrance = (EntranceViewModel)show.Rooms[0];

        Assert.Equal(["golem", "bottle"], entrance.Dangers.Select(d => d.Sprite));
        Assert.All(entrance.Dangers, d => Assert.False(d.IsRevealed));
    }

    [Fact]
    public void Entrance_ends_at_Yikes_after_skipping_the_reveal()
    {
        var sound = new RecordingPlayer();
        var show = new ShowViewModel(
            [new RoomInfo("entrance", "Cave Entrance", true), new RoomInfo("potions", "Poison Potions", true), new RoomInfo("liars", "Two Guardians", true)],
            sound: sound);
        show.JumpToRoom(0);
        var entrance = (EntranceViewModel)show.Rooms[0];

        Assert.Equal("Welcome, adventurers!", entrance.Headline);
        Assert.True(entrance.Advance()); // peek: first danger appears
        Assert.True(entrance.IsPeeking);
        Assert.True(entrance.Dangers[0].IsRevealed);
        Assert.Contains(Cue.Blip, sound.Played);

        Assert.True(entrance.Advance()); // skip the rest of the reveal
        Assert.True(entrance.AllRevealed);

        Assert.StartsWith("Yikes!", entrance.Headline);
        Assert.DoesNotContain(Cue.Cheer, sound.Played);
        Assert.False(entrance.Advance());

        entrance.Reset();
        Assert.False(entrance.IsPeeking);
        Assert.All(entrance.Dangers, d => Assert.False(d.IsRevealed));
    }

    [Fact]
    public void Treasure_finds_three_keys_then_opens_the_chest()
    {
        var sound = new RecordingPlayer();
        var show = new ShowViewModel([new RoomInfo("treasure", "Treasure Room", true)], sound: sound);
        show.JumpToRoom(0);
        var room = (TreasureViewModel)show.Rooms[0];

        Assert.Equal("chest", room.ChestSprite);
        for (int i = 1; i <= 3; i++)
        {
            for (int n = 0; n < 15 && room.KeysFound < i; n++) Assert.True(room.Advance());
            Assert.Equal(i, room.KeysFound);
            Assert.Equal(i == 3 ? Cue.Cheer : Cue.Idea, sound.Played[^1]);
            if (i < 3) Assert.True(room.Advance());
        }
        Assert.Equal("Keep the secret with the door!", room.Headline);
        Assert.Equal("Open the chest!", room.ButtonText);

        Assert.True(room.Advance());
        Assert.True(room.IsOpen);
        Assert.Equal("chest_open", room.ChestSprite);
        Assert.Equal(Cue.Treasure, sound.Played[^1]);
        Assert.Equal(GorillaMood.Cheer, show.Stage(0).Mood);

        Assert.False(room.Advance());
    }

    [Fact]
    public void The_lessons_are_the_talks_three_big_ideas()
    {
        var room = new TreasureViewModel();
        Assert.Equal(
            ["Test it", "Hunt bugs", "Think ahead"],
            room.Keys.Select(k => k.Label));
        Assert.Equal([LessonIdea.Test, LessonIdea.Debug, LessonIdea.Safety], room.Keys.Select(k => k.Idea));
    }

    [Fact]
    public void The_built_in_order_starts_at_the_entrance_and_ends_with_the_treasure()
    {
        var on = RoomCatalog.DefaultRooms.Where(r => r.Enabled).ToList();
        Assert.Equal("entrance", on[0].Id);
        Assert.Equal("treasure", on[^1].Id);
    }
}
