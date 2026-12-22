namespace GorillasCave.Rooms.Logic;

public enum SandwichStep { GetBread, DropBread, PutBananaOnBread, PeelBanana }
public enum SandwichResult { Perfect, PeelInside, BananaOnFloor, MissingTop, NoBread, BadOrder }

public sealed record Workbench
{
    public bool Holding { get; init; }
    public int Slices { get; init; }
    public bool Peeled { get; init; }
    public bool OnBread { get; init; }
    public bool Dropped { get; init; }
    public bool Stuck => OnBread && !Peeled;
    public bool Top => Slices == 2;
    public bool OpenSlice => Slices == 1 && !OnBread;
    public double StackY => 482 - Slices * 24 - (OnBread ? 36 : 0);
}

public static class SandwichMachine
{
    public static IReadOnlyList<SandwichStep> BuggyProgram { get; } =
        [SandwichStep.GetBread, SandwichStep.DropBread, SandwichStep.PutBananaOnBread,
         SandwichStep.PeelBanana, SandwichStep.GetBread, SandwichStep.DropBread];

    public static IReadOnlyList<SandwichStep> FixedProgram { get; } =
        [SandwichStep.GetBread, SandwichStep.DropBread, SandwichStep.PeelBanana,
         SandwichStep.PutBananaOnBread, SandwichStep.GetBread, SandwichStep.DropBread];

    public static string Describe(SandwichStep step) => step switch
    {
        SandwichStep.GetBread => "Get a slice of bread",
        SandwichStep.DropBread => "Drop a slice of bread",
        SandwichStep.PutBananaOnBread => "Put the banana on the bread",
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
                case SandwichStep.GetBread when bench.Holding:
                    badOrder = true;
                    log.Add("My claw is already holding a slice!");
                    break;
                case SandwichStep.GetBread:
                    bench = bench with { Holding = true };
                    log.Add("I've got one slice in my claw.");
                    break;
                case SandwichStep.DropBread when !bench.Holding:
                    badOrder = true;
                    log.Add("My claw is empty! Get a slice first.");
                    break;
                case SandwichStep.DropBread:
                    badOrder |= bench.OpenSlice;
                    log.Add(bench.OpenSlice ? "Oops! Bread right on top of bread."
                        : bench.Slices == 0 ? "Bottom slice on the plate." : "Top slice on!");
                    bench = bench with { Holding = false, Slices = bench.Slices + 1 };
                    break;
                case SandwichStep.PutBananaOnBread:
                    log.Add(!bench.OpenSlice ? "No open slice! The banana falls."
                        : bench.Peeled ? "Peeled banana on the bread." : "Banana on the bread. Peel and all!");
                    bench = bench with { OnBread = bench.OpenSlice, Dropped = !bench.OpenSlice };
                    break;
                case SandwichStep.PeelBanana:
                    if (!bench.OnBread && !bench.Dropped) bench = bench with { Peeled = true };
                    log.Add(bench.Stuck ? "Too late! The peel is stuck!"
                        : bench.Dropped ? "I can't peel a banana on the floor!" : "Banana peeled!");
                    break;
            }
            frames?.Add(bench);
        }

        var result = bench.Dropped ? SandwichResult.BananaOnFloor
            : badOrder ? SandwichResult.BadOrder
            : bench.Slices == 0 ? SandwichResult.NoBread
            : bench.Stuck ? SandwichResult.PeelInside
            : !bench.Top || !bench.OnBread || bench.Holding ? SandwichResult.MissingTop
            : SandwichResult.Perfect;
        return (result, log);
    }

    public static string Explain(SandwichResult result) => result switch
    {
        SandwichResult.Perfect => "Yum! A perfect banana sandwich.",
        SandwichResult.PeelInside => "Yuck! A banana went in with its peel on. Which block should move?",
        SandwichResult.BananaOnFloor => "Splat! The banana needs a slice of bread underneath.",
        SandwichResult.MissingTop => "Hmm. The top slice of bread is missing.",
        SandwichResult.NoBread => "No bread, no sandwich!",
        SandwichResult.BadOrder => "Get one slice, then drop it. Put the banana between slices.",
        _ => throw new ArgumentOutOfRangeException(nameof(result)),
    };
}
