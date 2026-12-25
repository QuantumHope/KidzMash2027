using Avalonia.Input;
using GorillasCave.Audio;
using GorillasCave.Rooms;
using GorillasCave.Show;

namespace GorillasCave.Tests;

public class AdventureTests
{
    private static ShowViewModel Show() =>
        new(RoomCatalog.DefaultRooms.Where(r => r.Enabled).ToList()) { AnimateWalks = false };

    [Fact]
    public void Custom_routes_keep_the_camps_keys_and_independent_paces()
    {
        var show = Show();
        List<int> camps = [];
        List<int> walks = [];
        int bugs = 0;
        for (int i = 0; i < 200 && show.Current is not FinaleViewModel; i++)
        {
            if (show.Current is WalkViewModel walk)
            {
                walks.Add(walk.Index);
                if (walk.Index is 1 or 3 or 6)
                {
                    walk.ChooseRoute();
                    if (walk.Index != 6) walk.ChangeAreaPace();
                    if (walk.Index == 1) walk.ChangeAreaPace();
                    foreach (var stop in walk.Stops.Where(s => s.Index is not (1 or 5 or 7))) stop.Toggle();
                    show.Next();
                    Assert.IsType<WalkViewModel>(show.Current);
                }
            }
            if (show.Current is RoomStageViewModel stage)
            {
                if (!stage.ShowingRoom) camps.Add(stage.Index);
                else if (stage.Room is BlocksViewModel { Solved: true }) bugs++;
            }
            show.Next();
        }
        Assert.IsType<FinaleViewModel>(show.Current);
        Assert.Equal([1, 3, 6, 9], walks);
        Assert.Equal([1, 5, 7], camps);
        Assert.Equal(3, bugs);
        Assert.Equal(Pace.Short, show.Rooms[1].Pace);
        Assert.Equal(Pace.Extended, show.Rooms[5].Pace);
        Assert.Equal(Pace.Standard, show.Rooms[7].Pace);
        Assert.All(show.Keys, key => Assert.True(key.Collected));
        Assert.True(Assert.IsType<TreasureViewModel>(show.Rooms[^1]).IsOpen);
        Assert.Equal(4, show.CompletedCount);
        Assert.Equal(show.Rooms.Count, show.NextRoomIndex);
        Assert.False(show.IsDone(2));
        Assert.Equal("On to level 5", show.Stage(1).ContinueText);
        show.JumpToLevel(5);
        show.Back();
        Assert.Same(show.Stage(1), show.Current);
        show.Restart();
        Assert.All(show.Rooms, room => Assert.Equal(Pace.Standard, room.Pace));
        Assert.Equal("On to level 2", show.Stage(1).ContinueText);
    }

    [Fact]
    public void Reopening_a_shortened_area_can_restore_its_first_room()
    {
        var show = Show();
        show.WalkTo(3);
        var first = Assert.IsType<WalkViewModel>(show.Current);
        first.ChooseRoute();
        first.Stops[0].Toggle();
        first.Apply();
        var second = Assert.IsType<WalkViewModel>(show.Current);
        Assert.Equal(4, second.Index);
        second.ChooseRoute();
        Assert.False(second.Stops[0].Included);
        second.Stops[0].Toggle();
        second.Apply();
        Assert.Equal(3, Assert.IsType<WalkViewModel>(show.Current).Index);
    }

    [Fact]
    public void Empty_route_stays_in_editor_and_back_discards_the_draft()
    {
        var show = Show();
        show.WalkTo(3);
        var walk = Assert.IsType<WalkViewModel>(show.Current);
        walk.ChooseRoute();
        walk.ChangeAreaPace();
        foreach (var stop in walk.Stops) stop.Toggle();
        show.Next();
        Assert.True(walk.EditingRoute);
        show.Back();
        Assert.False(walk.EditingRoute);
        Assert.Same(walk, show.Current);
        walk.ChooseRoute();
        Assert.All(walk.Stops, stop => Assert.True(stop.Included));
        Assert.Equal(Pace.Standard, walk.AreaPace);
    }

    [Theory]
    [InlineData(Pace.Short, 1, 2)]
    [InlineData(Pace.Standard, 2, 4)]
    [InlineData(Pace.Extended, 3, 8)]
    public void Clicker_finishes_each_route_with_exactly_three_camps(Pace pace, int bugs, int votes)
    {
        var show = Show();
        show.SetPace(pace);
        List<string> camps = [];
        int fixedBugs = 0, answered = 0;
        for (int i = 0; i < 250 && show.Current is not FinaleViewModel; i++)
        {
            if (show.Current is RoomStageViewModel stage)
            {
                if (!stage.ShowingRoom)
                {
                    camps.Add(stage.Room.Id);
                    Assert.NotNull(stage.Award);
                }
                else if (stage.Room is DoorsViewModel { IsChoosing: true } doors)
                {
                    doors.PickCommand.Execute(doors.Doors.Single(d => !d.IsOpen && !d.IsPicked));
                    continue;
                }
                else if (stage.Room is BlocksViewModel { Solved: true }) fixedBugs++;
                else if (stage.Room is GolemViewModel { Answered: true }) answered++;
            }
            show.Next();
        }
        Assert.IsType<FinaleViewModel>(show.Current);
        Assert.Equal(["doors", "blocks", "golem"], camps);
        Assert.Equal(bugs, fixedBugs);
        Assert.Equal(votes, answered);
        Assert.All(show.Keys, key => Assert.True(key.Collected));
        Assert.True(Assert.IsType<TreasureViewModel>(show.Rooms[^1]).IsOpen);
        Assert.Equal(9, show.CompletedCount);
    }

    [Fact]
    public void Loop_and_condition_are_actually_executed_and_edits_rewind()
    {
        var room = new BlocksViewModel();
        room.RunCommand.Execute(null);
        Assert.Equal(1, room.Position);
        room.Advance();
        Assert.Equal(3, room.Position);
        Assert.False(room.Solved);
        room.ChangeCountCommand.Execute(null);
        Assert.Equal(0, room.Position);
        room.RunCommand.Execute(null);
        room.Advance();
        Assert.True(room.Solved);
        room.Advance();
        room.RunCommand.Execute(null);
        room.Advance();
        Assert.False(room.Solved);
        Assert.Equal(3, room.Position);
        room.ChangeTestCommand.Execute(null);
        room.RunCommand.Execute(null);
        room.Advance();
        Assert.True(room.Solved);
        room.Advance();
        room.ChangeCountCommand.Execute(null);
        room.RunCommand.Execute(null);
        room.Advance();
        Assert.Equal(6, room.Position);
        Assert.True(room.Solved);
        Assert.False(room.Advance());
        room.ChangeCountCommand.Execute(null);
        room.RunCommand.Execute(null);
        room.Advance();
        Assert.False(room.Solved);
        Assert.Contains("Off the track", room.Message);
    }

    [Theory]
    [InlineData(Key.U, PresenterAction.Music)]
    [InlineData(Key.C, PresenterAction.Crowd)]
    [InlineData(Key.P, PresenterAction.ChangePace)]
    [InlineData(Key.T, PresenterAction.Timing)]
    [InlineData(Key.V, PresenterAction.Vault)]
    public void Presenter_keys_leave_typing_alone(Key key, PresenterAction action)
    {
        Assert.Equal(action, PresenterKeys.Map(key, false).Action);
        Assert.Equal(PresenterAction.None, PresenterKeys.Map(key, true).Action);
    }

    [Fact]
    public void Crowd_games_return_to_the_exact_puzzle_and_vault_jump_closes_them()
    {
        var show = Show();
        show.JumpToLevel(5);
        show.Next();
        var room = Assert.IsType<BlocksViewModel>(show.Rooms[5]);
        int position = room.Position;
        show.CrowdMoment();
        Assert.Equal("Program the wizard", show.Crowd!.Title);
        for (int i = 0; i < 3; i++) show.Next();
        Assert.Null(show.Crowd);
        Assert.Equal(position, room.Position);
        show.CrowdMoment();
        show.JumpToVault();
        Assert.Null(show.Crowd);
        Assert.IsType<TreasureViewModel>(Assert.IsType<RoomStageViewModel>(show.Current).Room);
    }

    [Fact]
    public void Notes_key_is_available_with_a_text_box_focused()
    {
        Assert.Equal(PresenterAction.Notes, PresenterKeys.Map(Key.F2, true).Action);
        var show = Show();
        show.JumpToVault();
        Assert.Contains("broccoli", show.PresenterNote);
        Assert.Contains("elapsed", show.TimeCheck);
    }

    [Fact]
    public void Every_track_is_packaged_and_music_can_stop_without_muting_effects()
    {
        foreach (var act in Enum.GetValues<Act>())
        {
            var samples = Synth.Sample(act.ToString());
            Assert.Equal(20 * Synth.SampleRate, samples.Length);
            Assert.Contains(samples, s => s > 0.01f);
        }
        Assert.Equal(3 * Synth.SampleRate, Synth.Sample("Key").Length);
        var mixer = new Mixer { Ambient = false };
        short[] output = new short[64];
        mixer.SetLoop([.2f, -.2f]);
        mixer.Render(output);
        Assert.NotEqual(0, output[^1]);
        mixer.SetLoop(null);
        mixer.Render(output);
        Assert.All(output, s => Assert.Equal(0, s));
        mixer.Play([.4f]);
        mixer.Render(output);
        Assert.NotEqual(0, output[0]);
    }
}
