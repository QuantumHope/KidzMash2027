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
        {
            if (room is DoorsViewModel { IsChoosing: true } doors)
                doors.PickCommand.Execute(doors.Doors[0]);
            else if (!room.Advance()) return presses;
        }
        throw new Xunit.Sdk.XunitException($"{room.GetType().Name} still wasn't finished after {limit} presses of Next.");
    }

    public static TheoryData<string> AllRooms() => ["entrance", "potions", "liars", "deduction", "machines", "doors", "golem", "morality", "bigask", "treasure"];

    [Theory]
    [MemberData(nameof(AllRooms))]
    public void Presenter_and_door_choice_get_through_every_room(string id)
    {
        var room = RoomCatalog.Create(new RoomInfo(id, id, true), 1);
        PressNextUntilDone(room);
    }

    [Fact]
    public void Broken_machine_finishes_when_peel_is_moved_to_the_very_top()
    {
        var room = new MachinesViewModel();
        room.Advance();
        room.Advance();
        var peel = room.Lines.First(l => l.Step == SandwichStep.PeelBanana);
        room.SelectCommand.Execute(peel);
        room.MoveUpCommand.Execute(null);
        room.MoveUpCommand.Execute(null);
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
        var banana = room.Lines.First(l => l.Step == SandwichStep.DropBanana);
        room.SelectCommand.Execute(banana);
        room.MoveUpCommand.Execute(null);

        PressNextUntilDone(room);
        Assert.True(room.IsFixed && room.Bench.Top);
    }

    [Fact]
    public void Bags_sample_with_replacement_and_reveal_together()
    {
        var room = new PotionsViewModel(new Random(17));
        foreach (var bag in room.Bags)
        {
            Assert.Equal(20, bag.Contents.Length);
            for (int i = 0; i < 100; i++) bag.DrawCommand.Execute(null);
            Assert.Equal(100, bag.BlueCount + bag.RedCount);
        }

        room.RevealCommand.Execute(null);
        Assert.All(room.Bags, bag =>
        {
            Assert.True(bag.Revealed);
            bag.Draw();
            Assert.Equal(100, bag.BlueCount + bag.RedCount);
        });
        Assert.True(room.Advance());
        Assert.All(room.Bags, bag => Assert.Null(bag.LastColor));
    }

    [Fact]
    public void Three_missions_each_offer_two_bags_and_get_closer_before_careers()
    {
        var room = new PotionsViewModel();
        foreach (var (mission, winner, gap) in new[] { ("lake", "Bag 2", 10), ("dragon", "Bag 1", 4), ("lava", "Bag 2", 1) })
        {
            Assert.False(room.ShowingCareers);
            Assert.False(room.Revealed);
            Assert.Contains(mission, room.MissionText);
            Assert.Equal(["Bag 1", "Bag 2"], room.Bags.Select(b => b.Name));
            Assert.All(room.Bags, b => Assert.Equal(0, b.BlueCount + b.RedCount));
            var ranked = room.Bags.OrderByDescending(b => b.BlueTotal).ToArray();
            Assert.Equal(winner, ranked[0].Name);
            Assert.Equal(gap, ranked[0].BlueTotal - ranked[1].BlueTotal);
            for (int i = 0; i < 8; i++) Assert.True(room.Advance());
            Assert.All(room.Bags, b => Assert.Equal(8, b.BlueCount + b.RedCount));
            Assert.True(room.Advance());
            Assert.True(room.Revealed);
            Assert.Contains(winner, room.Summary);
            Assert.True(room.Advance());
        }
        Assert.True(room.ShowingCareers);
        Assert.False(room.Advance());
        room.Reset();
        Assert.False(room.ShowingCareers);
        Assert.False(room.Revealed);
        Assert.StartsWith("1 of 3", room.MissionText);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Door_vote_waits_for_a_click_and_reveals_the_choice_first(bool swap)
    {
        var room = new DoorsViewModel(new Random(22));
        var sounds = new List<GorillasCave.Audio.Cue>();
        room.Cued += sounds.Add;
        room.PickCommand.Execute(room.Doors[1]);
        for (int i = 0; i < 100 && !room.IsChoosing; i++) room.TickAnimation();
        var opened = Assert.Single(room.Doors, d => d.IsOpen);
        Assert.Equal("banana_rotten", opened.Behind);
        room.PickCommand.Execute(opened);
        room.Advance();
        Assert.True(room.IsChoosing);
        Assert.True(room.ShowQuestion);
        Assert.False(room.ShowSwitchOdds);
        var choice = room.Doors.Single(d => !d.IsOpen && d.IsPicked != swap);
        room.PickCommand.Execute(choice);
        room.PickCommand.Execute(room.Doors[1]);
        for (int i = 0; i < 200 && !room.IsRevealed; i++)
        {
            room.TickAnimation();
            if (room.Doors.Count(d => d.IsOpen) == 2) Assert.True(choice.IsOpen);
        }
        Assert.True(room.CanSimulate);
        Assert.True(choice.IsPicked);
        Assert.Single(room.Doors, d => d.Behind == "banana_gold");
        Assert.Equal(2, sounds.Count(c => c == GorillasCave.Audio.Cue.Laugh));
        Assert.Equal(3, sounds.Count(c => c == GorillasCave.Audio.Cue.Rumble));
    }

    [Fact]
    public void Door_explanation_reveals_stay_before_switch()
    {
        var room = new DoorsViewModel(new Random(22));
        room.Advance();
        room.Advance();
        room.PickCommand.Execute(room.Doors[0]);
        room.Advance();
        room.Advance();
        room.Advance();
        Assert.True(room.ShowTally);
        Assert.False(room.ShowQuestion);

        Assert.True(room.Advance());
        Assert.True(room.ShowQuestion);
        Assert.True(room.ShowMoral);
        Assert.False(room.ShowSwitchOdds);

        Assert.True(room.Advance());
        Assert.True(room.ShowSwitchOdds);
        Assert.True(room.ShowThreeOdds);
        Assert.True(room.Advance());
        Assert.False(room.ShowQuestion);
        Assert.False(room.ShowThreeOdds);
        Assert.True(room.ShowSeven);
        Assert.Equal(7, room.ExampleDoors.Count);
        Assert.All(room.ExampleDoors, door => Assert.False(door.IsOpen));
        Assert.True(room.Advance());
        Assert.Equal(new[] { "1", "7" }, room.ExampleDoors.Where(d => !d.IsOpen).Select(d => d.Label));
        Assert.False(room.ShowSevenOdds);
        Assert.True(room.Advance());
        Assert.True(room.ShowSevenOdds);
        Assert.False(room.Advance());
    }

    [Fact]
    public void Retry_after_explanation_closes_every_door_and_clears_tally()
    {
        var room = new DoorsViewModel(new Random(22));
        PressNextUntilDone(room);
        Assert.True(room.ShowMoral);
        Assert.False(room.ShowTally);
        room.RetryCommand.Execute(null);
        Assert.False(room.ShowSeven);
        Assert.False(room.ShowSevenOdds);
        Assert.All(room.ExampleDoors, door => Assert.False(door.IsOpen));
        Assert.True(room.ShowDoors);
        Assert.False(room.ShowMoral);
        Assert.False(room.ShowSwitchOdds);
        Assert.False(room.ShowQuestion);
        Assert.Equal(0, room.RoundsPlayed);
        Assert.All(room.Doors, d => Assert.False(d.IsPicked || d.IsOpen));
        room.Advance();
        room.Advance();
        Assert.True(room.IsChoosing);
    }

    [Fact]
    public void Sandwich_frames_show_the_peel_trapped_only_in_the_buggy_run()
    {
        var frames = new List<Workbench>();
        SandwichMachine.Run(SandwichMachine.BuggyProgram, frames);
        Assert.True(frames[3].Stuck);
        frames.Clear();
        SandwichMachine.Run(SandwichMachine.FixedProgram, frames);
        Assert.True(frames[3].Peeled);
        Assert.False(frames[2].OnBread);
        Assert.True(frames[3].HoldingBanana);
        Assert.False(frames[3].OnBread);
        Assert.True(frames[4].OnBread);
        Assert.False(frames[4].HoldingBanana);
        Assert.True(frames[7].HoldingBanana);
        Assert.Equal(2, frames[8].Bananas);
        Assert.False(frames[^1].Stuck);
        Assert.True(frames[^1].Top);
        Assert.Equal([0, 1, 1, 1, 1, 1, 2, 2, 2, 2, 3], frames.Select(f => f.Slices));
        Assert.Equal([0, 5, 9], frames.Select((f, i) => f.Holding ? i : -1).Where(i => i >= 0));
    }

    [Fact]
    public void Robot_drops_bread_even_if_the_kids_skip_the_filling()
    {
        var frames = new List<Workbench>();
        var result = SandwichMachine.Run([SandwichStep.GetBread, SandwichStep.DropBread,
            SandwichStep.GetBread, SandwichStep.DropBread], frames);
        Assert.Equal(SandwichResult.BadOrder, result.Result);
        Assert.False(frames[^1].Holding);
        Assert.Equal(2, frames[^1].Slices);
        Assert.Equal(frames[1].StackY - 24, frames[^1].StackY);
    }

    [Fact]
    public void Robot_can_rewind_each_block_and_edit_mid_run()
    {
        var room = new MachinesViewModel();
        var states = new List<(Workbench, string)> { (room.Bench, room.MachineSays) };
        while (room.Position < room.Lines.Count)
        {
            Assert.True(room.Advance());
            Assert.Equal(states.Count, room.Lines.Single(l => l.IsRunning).Number);
            states.Add((room.Bench, room.MachineSays));
        }
        Assert.True(room.Bench.Stuck && room.Bench.Top);
        for (int i = states.Count - 2; i >= 0; i--)
        {
            room.StepBackCommand.Execute(null);
            Assert.Equal(states[i], (room.Bench, room.MachineSays));
            Assert.False(room.Bench.Top);
        }
        Assert.False(room.StepBackCommand.CanExecute(null));
        room.Advance();
        room.MoveTo(room.Lines[4], 3);
        Assert.Equal(0, room.Position);
        Assert.True(room.IsFixed);
        Assert.False(room.Bench.Holding);
        room.Advance();
        room.RestartCommand.Execute(null);
        Assert.True(room.IsFixed);
        Assert.Equal(0, room.Position);
    }

    [Fact]
    public void Hiding_the_tray_preserves_the_program_and_reset_hides_it_again()
    {
        var room = new MoralityViewModel();
        Assert.False(room.RulesVisible);
        room.ToggleRulesCommand.Execute(null);
        Assert.True(room.RulesVisible);
        var block = room.Available[0];
        room.Toggle(block);
        room.ToggleRulesCommand.Execute(null);
        Assert.False(room.RulesVisible);
        Assert.Equal(block, Assert.Single(room.Rules));
        room.ToggleRulesCommand.Execute(null);
        room.Reset();
        Assert.False(room.RulesVisible);
    }

    [Fact]
    public void Both_lights_change_before_the_robot_stops_and_waits_for_green()
    {
        var drive = new CityDrive(DrivingRule.Red);
        List<Signal> first = [], turn = [];
        for (int i = 0; i < 600 && !drive.Arrived; i++)
        {
            if (first.Count == 0 || first[^1] != drive.FirstSignal) first.Add(drive.FirstSignal);
            if (turn.Count == 0 || turn[^1] != drive.TurnSignal) turn.Add(drive.TurnSignal);
            drive.Step();
        }
        Signal[] expected = [Signal.Green, Signal.Yellow, Signal.Red, Signal.Green];
        Assert.Equal(expected, first);
        Assert.Equal(expected, turn);
    }

    [Fact]
    public void Traffic_blocks_change_the_drive_and_can_be_removed()
    {
        var room = new MoralityViewModel();
        var clear = room.Available.Single(b => b.Rule == DrivingRule.Clear);
        room.Toggle(clear);
        room.Advance();
        room.Toggle(clear);
        Assert.Single(room.Rules);
        room.Advance();
        Assert.True(room.Drive.RanRed);
        Assert.True(room.Drive.MissedStop);
        Assert.All(room.Drive.Bananas, b => Assert.False(b.Flat));
        room.Toggle(clear);
        Assert.Empty(room.Rules);
        room.Advance();
        room.Advance();
        Assert.Equal(2, room.Drive.Bananas.Count(b => b.Flat));
        Assert.True(room.Drive.WentWrongWay);
        room.Reset();
        Assert.False(room.CanVote);
        Assert.Equal(0, room.Drive.Distance);
        Assert.All(room.Drive.Bananas, b => Assert.False(b.Flat));
    }

    [Fact]
    public void Yellow_speed_bursts_warn_twice_without_skipping_stops_and_music_preserves_the_route()
    {
        var rules = DrivingRule.Red | DrivingRule.Stop | DrivingRule.Clear | DrivingRule.Right
            | DrivingRule.OneWay | DrivingRule.Barriers;
        var normal = new CityDrive(rules);
        var music = new CityDrive(rules | DrivingRule.Music);
        var fast = new CityDrive(rules | DrivingRule.SpeedOnYellow);
        int warnings = 0;
        for (int i = 0; i < 600 && !normal.Arrived; i++)
        {
            normal.Step();
            music.Step();
            Assert.Equal(normal.Distance, music.Distance);
            int before = fast.Distance;
            fast.Step();
            if (!fast.Violation) continue;
            warnings++;
            Assert.Equal(warnings == 1 ? 2 : 10, fast.Distance - before);
        }
        Assert.Equal(2, warnings);
        Assert.True(fast.Arrived && fast.TurnedOnRed && fast.SpedOnYellow);
        Assert.False(fast.Safe || fast.RanRed || fast.MissedStop);
        Assert.True(normal.Safe && music.Safe);
    }

    [Fact]
    public void Clicker_removes_the_risky_rule_before_the_final_music_drive()
    {
        var room = new MoralityViewModel();
        PressNextUntilDone(room);
        Assert.True(room.Drive.Safe && room.Drive.MusicEnabled);
        Assert.False(room.Drive.SpedOnYellow);
    }

    [Fact]
    public void Right_on_red_requires_a_stop_and_clear_crossing()
    {
        var basic = DrivingRule.Red | DrivingRule.Stop | DrivingRule.OneWay | DrivingRule.Barriers;
        var normal = new CityDrive(basic | DrivingRule.Clear);
        var faster = new CityDrive(basic | DrivingRule.Clear | DrivingRule.Right);
        var unsafeDrive = new CityDrive(basic | DrivingRule.Right);
        int stopped = 0;
        for (int i = 0; i < 600 && !faster.Arrived; i++)
        {
            if (faster.Distance == CityDrive.Turn - 60) stopped++;
            faster.Step();
            normal.Step();
            unsafeDrive.Step();
            if (faster.TurnedOnRed) Assert.True(faster.Bananas[1].Clear);
        }
        Assert.True(stopped >= 18);
        Assert.True(faster.Safe && faster.TurnedOnRed && faster.TurnSignal == Signal.Red);
        Assert.False(normal.Arrived);
        for (int i = 0; i < 100; i++) normal.Step();
        Assert.True(normal.Safe && normal.TurnSignal == Signal.Green);
        Assert.False(unsafeDrive.TurnedOnRed);
        Assert.True(unsafeDrive.Bananas[2].Flat);
    }

    [Fact]
    public void Guessing_the_password_opens_the_golem_door()
    {
        var room = new GolemViewModel();
        room.AskCommand.Execute(room.Questions[2]);
        room.Guess = "bananas";
        room.UnlockCommand.Execute(null);

        Assert.True(room.DoorOpen);
    }

    [Fact]
    public void Each_guardian_leaves_two_options_and_together_they_pick_one()
    {
        var room = new LiarsViewModel();
        Assert.Equal(2, room.Doors.Count(d => d.Symbol == "star"));
        Assert.Equal(2, room.Doors.Count(d => !d.OnEnd));
        var safe = Assert.Single(room.Doors, d => d.IsSafe);
        Assert.Equal(3, safe.Number);
        room.Advance();
        Assert.False(room.OpenCommand.CanExecute(safe));
        room.Advance();
        Assert.True(room.OpenCommand.CanExecute(safe));
        room.Advance();
        Assert.True(safe.IsOpen);
        room.Reset();
        Assert.False(safe.IsOpen);
        Assert.Empty(room.ClueText);
        Assert.False(room.CanChoose);
        Assert.False(room.OpenCommand.CanExecute(safe));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void After_the_wrong_guardian_door_Next_starts_the_harder_round(int number)
    {
        var room = new LiarsViewModel();
        room.Advance();
        room.Advance();
        room.OpenCommand.Execute(room.Doors[number - 1]);
        var prompt = room.Prompt;

        Assert.Contains("Bats", prompt);
        Assert.True(room.Advance());
        Assert.Equal(6, room.Doors.Count);
        Assert.False(room.OpenCommand.CanExecute(room.Doors[2]));
    }
}
