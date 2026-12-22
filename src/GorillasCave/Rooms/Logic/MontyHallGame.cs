namespace GorillasCave.Rooms.Logic;

/// <summary>
/// The three-doors puzzle. One door hides the golden banana. You pick a door, the gorilla (who knows where the
/// banana is) opens a different door with a rotten banana behind it, and then you can stay or switch.
/// Doors are numbered 0, 1 and 2.
/// </summary>
public sealed class MontyHallGame
{
    private readonly Random _random;

    public MontyHallGame(Random random)
    {
        _random = random;
        PrizeDoor = random.Next(3);
    }

    public int PrizeDoor { get; }
    public int? Picked { get; private set; }
    public int? Opened { get; private set; }

    /// <summary>The door you'd move to if you switch.</summary>
    public int SwitchDoor => Picked is int p && Opened is int o ? 3 - p - o : throw new InvalidOperationException("Pick a door first.");

    /// <summary>Picks a door and returns the empty door the gorilla opens.</summary>
    public int Pick(int door)
    {
        if (door is < 0 or > 2) throw new ArgumentOutOfRangeException(nameof(door), "Doors are 0, 1 and 2.");
        Picked = door;
        var choices = Enumerable.Range(0, 3).Where(d => d != door && d != PrizeDoor).ToArray();
        Opened = choices[_random.Next(choices.Length)];
        return Opened.Value;
    }

    /// <summary>The door you end up with, and whether the banana is behind it.</summary>
    public (int Door, bool Won) Finish(bool switchDoors)
    {
        int door = switchDoors ? SwitchDoor : Picked ?? throw new InvalidOperationException("Pick a door first.");
        return (door, door == PrizeDoor);
    }

    /// <summary>Plays many rounds: one player always stays, the other always switches. Returns each one's wins.</summary>
    public static (int StayWins, int SwitchWins) Simulate(int rounds, Random random)
    {
        int stay = 0, swap = 0;
        for (int i = 0; i < rounds; i++)
        {
            var game = new MontyHallGame(random);
            game.Pick(random.Next(3));
            if (game.Finish(false).Won) stay++;
            if (game.Finish(true).Won) swap++;
        }
        return (stay, swap);
    }

    /// <summary>The same as <see cref="Simulate"/>, but round by round, so the screen can count up as it goes.</summary>
    public static IReadOnlyList<(bool StayWon, bool SwitchWon)> Rounds(int rounds, Random random)
    {
        var results = new List<(bool, bool)>(rounds);
        for (int i = 0; i < rounds; i++)
        {
            var game = new MontyHallGame(random);
            game.Pick(random.Next(3));
            results.Add((game.Finish(false).Won, game.Finish(true).Won));
        }
        return results;
    }
}
