namespace GorillasCave.Rooms.Logic;

public enum SandwichStep { GetBread, DropBread, GetBanana, DropBanana, PeelBanana }
public enum SandwichResult { Perfect, PeelInside, BananaOnFloor, MissingTop, NoBread, BadOrder }

public sealed record Banana(double X, double Y, bool Peeled = false, bool Placed = false)
{
    public Banana Peel() => Placed ? this : this with { Peeled = true };
}

public sealed record Workbench
{
    public bool Holding { get; init; }
    public bool HoldingBanana { get; init; }
    public int Slices { get; init; }
    public Banana Fruit { get; init; } = new(902, 441);
    public bool Dropped { get; init; }
    public bool OnBread => Fruit.Placed && !Dropped;
    public bool Stuck => OnBread && !Fruit.Peeled;
    public bool OpenSlice => Slices == 1 && !OnBread;
    public bool Top => Slices == 2;
    public bool Bottom => Slices >= 1;
    public double StackY => 482 - Slices * 24 - (OnBread ? 25 : 0);

    public double TopY { get; init; }

    public Workbench DropSlice() => this with
    {
        Holding = false,
        Slices = Slices + 1,
        TopY = StackY - 24
    };

    public Workbench GetBanana() => this with
    {
        HoldingBanana = true,
        Fruit = Fruit with { X = 1036, Y = 315 }
    };

    public Workbench PlaceBanana() => this with
    {
        HoldingBanana = false,
        Dropped = !OpenSlice,
        Fruit = Fruit with
        {
            Placed = true,
            X = OpenSlice ? 1036 : 668,
            Y = OpenSlice ? StackY - 30 : 558
        }
    };
}

public static class SandwichMachine
{
    public static IReadOnlyList<SandwichStep> BuggyProgram { get; } =
        [SandwichStep.GetBread, SandwichStep.DropBread, SandwichStep.GetBanana, SandwichStep.DropBanana,
         SandwichStep.PeelBanana,
         SandwichStep.GetBread, SandwichStep.DropBread];

    public static IReadOnlyList<SandwichStep> FixedProgram { get; } =
        [SandwichStep.GetBread, SandwichStep.DropBread, SandwichStep.GetBanana,
         SandwichStep.PeelBanana, SandwichStep.DropBanana,
         SandwichStep.GetBread, SandwichStep.DropBread];

    public static string Describe(SandwichStep step) => step switch
    {
        SandwichStep.GetBread => "Get a slice of bread",
        SandwichStep.DropBread => "Drop a slice of bread over the plate",
        SandwichStep.GetBanana => "Get the banana",
        SandwichStep.DropBanana => "Drop the banana over the plate",
        SandwichStep.PeelBanana => "Peel the banana",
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
                    log.Add(bench.OpenSlice ? "Oops! Bread right on top of bread." :
                        bench.Bottom ? "Top slice on!" : "Bottom slice on the plate.");
                    bench = bench.DropSlice();
                    break;
                case SandwichStep.GetBanana when bench.Fruit.Placed:
                    badOrder = true;
                    log.Add("I already dropped the banana!");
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
                        : bench.Fruit.Peeled ? "Peeled banana on the bread." : "Banana on the bread. Peel and all!");
                    bench = bench.PlaceBanana();
                    break;
                case SandwichStep.PeelBanana:
                    bench = bench with { Fruit = bench.Fruit.Peel() };
                    log.Add(bench.Stuck ? "Too late! A peel is stuck in the stack."
                        : bench.Dropped ? "I can't peel a banana on the floor!" : "Banana peeled!");
                    break;
            }
            frames?.Add(bench);
        }

        var result = bench.Dropped ? SandwichResult.BananaOnFloor
            : badOrder ? SandwichResult.BadOrder
            : bench.Slices == 0 ? SandwichResult.NoBread
            : bench.Stuck ? SandwichResult.PeelInside
            : !bench.Top || !bench.OnBread || bench.Holding || bench.HoldingBanana ? SandwichResult.MissingTop
            : SandwichResult.Perfect;
        return (result, log);
    }

    public static string Explain(SandwichResult result) => result switch
    {
        SandwichResult.Perfect => "Yum! A perfect banana sandwich.",
        SandwichResult.PeelInside => "Yuck! The banana went in with its peel on. Which block should move?",
        SandwichResult.BananaOnFloor => "Splat! Put a slice of bread down first.",
        SandwichResult.MissingTop => "Hmm. The top slice of bread is missing.",
        SandwichResult.NoBread => "No bread, no sandwich!",
        SandwichResult.BadOrder => "Get one slice, then drop it. Put a banana between slices.",
        _ => throw new ArgumentOutOfRangeException(nameof(result)),
    };
}
