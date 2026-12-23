namespace GorillasCave.Rooms.Logic;

public enum SandwichStep { GetBread, DropBread, GetBanana, DropBanana, PeelBanana }
public enum SandwichResult { Perfect, PeelInside, BananaOnFloor, MissingTop, NoBread, BadOrder }

public sealed record Banana(double X, double Y, bool Peeled = false, bool Placed = false)
{
    public string Sprite => Peeled ? "banana_peeled" : "banana";
    public Banana Peel() => Placed ? this : this with { Peeled = true };
}

public sealed record Workbench
{
    public bool Holding { get; init; }
    public bool HoldingBanana { get; init; }
    public int Slices { get; init; }
    public int Bananas { get; init; }
    public bool Dropped { get; init; }
    public bool Stuck { get; init; }
    public bool OpenSlice { get; init; }
    public bool OnBread => Bananas > 0;
    public bool Top => Slices == 3;
    public bool Bottom => Slices >= 1;
    public bool Middle => Slices >= 2;
    public Banana First { get; init; } = new(902, 421);
    public Banana Second { get; init; } = new(902, 370);
    public bool Peeled => First.Peeled && Second.Peeled;
    public double MiddleY { get; init; }
    public double TopY { get; init; }
    public double StackY => 468 - Slices * 24 - Bananas * 25;
    public double ClawX => Holding || HoldingBanana ? 902 : Slices > 0 ? 1050 : 780;

    public Workbench DropSlice() => this with
    {
        Holding = false, OpenSlice = true, Slices = Slices + 1,
        MiddleY = Slices == 1 ? StackY - 24 : MiddleY,
        TopY = Slices == 2 ? StackY - 24 : TopY
    };

    public Workbench GetBanana()
    {
        var fruit = (First.Placed ? Second : First) with { X = 888, Y = 305 };
        return this with
        {
            HoldingBanana = true,
            First = First.Placed ? First : fruit,
            Second = First.Placed ? fruit : Second
        };
    }

    public Workbench PlaceBanana()
    {
        var fruit = First.Placed ? Second : First;
        var placed = fruit with
        {
            Placed = true,
            X = OpenSlice ? 1036 : First.Placed ? 998 : 902,
            Y = OpenSlice ? StackY - 30 : 501
        };
        return this with
        {
            HoldingBanana = false,
            First = First.Placed ? First : placed,
            Second = First.Placed ? placed : Second,
            Bananas = Bananas + (OpenSlice ? 1 : 0),
            Dropped = Dropped || !OpenSlice,
            Stuck = Stuck || (OpenSlice && !fruit.Peeled),
            OpenSlice = false
        };
    }
}

public static class SandwichMachine
{
    public static IReadOnlyList<SandwichStep> BuggyProgram { get; } =
        [SandwichStep.GetBread, SandwichStep.DropBread, SandwichStep.GetBanana, SandwichStep.DropBanana,
         SandwichStep.PeelBanana,
         SandwichStep.GetBread, SandwichStep.DropBread, SandwichStep.GetBanana, SandwichStep.DropBanana,
         SandwichStep.GetBread, SandwichStep.DropBread];

    public static IReadOnlyList<SandwichStep> FixedProgram { get; } =
        [SandwichStep.GetBread, SandwichStep.DropBread, SandwichStep.GetBanana,
         SandwichStep.PeelBanana, SandwichStep.DropBanana,
         SandwichStep.GetBread, SandwichStep.DropBread, SandwichStep.GetBanana, SandwichStep.DropBanana,
         SandwichStep.GetBread, SandwichStep.DropBread];

    public static string Describe(SandwichStep step) => step switch
    {
        SandwichStep.GetBread => "Get a slice of bread",
        SandwichStep.DropBread => "Drop a slice of bread over the plate",
        SandwichStep.GetBanana => "Get the banana",
        SandwichStep.DropBanana => "Drop the banana over the plate",
        SandwichStep.PeelBanana => "Peel both bananas",
        _ => throw new ArgumentOutOfRangeException(nameof(step)),
    };

    public static (SandwichResult Result, IReadOnlyList<string> Log) Run(IEnumerable<SandwichStep> program, List<Workbench>? frames = null)
    {
        var bench = new Workbench();
        var log = new List<string>();
        bool badOrder = false;
        foreach (var step in program)
        {
            switch (step)
            {
                case SandwichStep.GetBread or SandwichStep.GetBanana when bench.Holding || bench.HoldingBanana:
                    badOrder = true;
                    log.Add(bench.Holding ? "My claw already has bread!" : "My claw already has a banana!");
                    break;
                case SandwichStep.GetBread:
                    bench = bench with { Holding = true };
                    log.Add("I've got one slice in my claw.");
                    break;
                case SandwichStep.DropBread when !bench.Holding:
                    badOrder = true;
                    log.Add("Get a slice of bread first.");
                    break;
                case SandwichStep.DropBread:
                    badOrder |= bench.OpenSlice;
                    log.Add(bench.OpenSlice ? "Oops! Bread right on top of bread." : bench.Slices switch
                    {
                        0 => "Bottom slice on the plate.",
                        1 => "Middle slice on!",
                        _ => "Top slice on!"
                    });
                    bench = bench.DropSlice();
                    break;
                case SandwichStep.GetBanana when bench.Second.Placed:
                    badOrder = true;
                    log.Add("No bananas left!");
                    break;
                case SandwichStep.GetBanana:
                    bench = bench.GetBanana();
                    log.Add("I've got a banana in my claw.");
                    break;
                case SandwichStep.DropBanana when !bench.HoldingBanana:
                    badOrder = true;
                    log.Add("Get a banana first.");
                    break;
                case SandwichStep.DropBanana:
                    log.Add(!bench.OpenSlice ? "No open slice! The banana falls."
                        : bench.Second.Peeled ? "Peeled banana on the bread." : "Banana on the bread. Peel and all!");
                    bench = bench.PlaceBanana();
                    break;
                case SandwichStep.PeelBanana:
                    bench = bench with { First = bench.First.Peel(), Second = bench.Second.Peel() };
                    log.Add(bench.Stuck ? "Too late! A peel is stuck in the stack."
                        : bench.Dropped ? "I can't peel a banana on the floor!" : "Both bananas peeled!");
                    break;
            }
            frames?.Add(bench);
        }

        var result = bench.Dropped ? SandwichResult.BananaOnFloor
            : badOrder ? SandwichResult.BadOrder
            : bench.Slices == 0 ? SandwichResult.NoBread
            : bench.Stuck ? SandwichResult.PeelInside
            : !bench.Top || bench.Bananas != 2 || bench.Holding || bench.HoldingBanana ? SandwichResult.MissingTop
            : SandwichResult.Perfect;
        return (result, log);
    }

    public static string Explain(SandwichResult result) => result switch
    {
        SandwichResult.Perfect => "Yum! A perfect double-decker sandwich.",
        SandwichResult.PeelInside => "Yuck! A banana went in with its peel on. Which block should move?",
        SandwichResult.BananaOnFloor => "Splat! Each banana needs its own slice underneath.",
        SandwichResult.MissingTop => "Hmm. The top slice of bread is missing.",
        SandwichResult.NoBread => "No bread, no sandwich!",
        SandwichResult.BadOrder => "Get one slice, then drop it. Put a banana between slices.",
        _ => throw new ArgumentOutOfRangeException(nameof(result)),
    };
}
