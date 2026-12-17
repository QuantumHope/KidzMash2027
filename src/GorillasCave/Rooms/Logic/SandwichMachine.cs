namespace GorillasCave.Rooms.Logic;

public enum SandwichStep
{
    GetBread,
    PutBananaOnBread,
    PeelBanana,
    PutBreadOnTop,
}

public enum SandwichResult
{
    Perfect,
    PeelInside,
    BananaOnFloor,
    MissingTop,
    NoBread,
}

/// <summary>
/// A very literal sandwich robot. It does exactly what each step says, in order, even when that's silly.
/// That's the whole lesson of the Broken Machine room.
/// </summary>
public static class SandwichMachine
{
    /// <summary>The program as it starts in the room, with the bug: the peeling happens too late.</summary>
    public static IReadOnlyList<SandwichStep> BuggyProgram { get; } =
        [SandwichStep.GetBread, SandwichStep.PutBananaOnBread, SandwichStep.PeelBanana, SandwichStep.PutBreadOnTop];

    public static IReadOnlyList<SandwichStep> FixedProgram { get; } =
        [SandwichStep.GetBread, SandwichStep.PeelBanana, SandwichStep.PutBananaOnBread, SandwichStep.PutBreadOnTop];

    public static string Describe(SandwichStep step) => step switch
    {
        SandwichStep.GetBread => "Get two slices of bread",
        SandwichStep.PutBananaOnBread => "Put the banana on the bread",
        SandwichStep.PeelBanana => "Peel the banana",
        SandwichStep.PutBreadOnTop => "Put the bread on top",
        _ => step.ToString(),
    };

    /// <summary>Runs the program and says what the robot did at each step.</summary>
    public static (SandwichResult Result, IReadOnlyList<string> Log) Run(IEnumerable<SandwichStep> program)
    {
        bool bread = false, peeled = false, bananaOnBread = false, bananaOnFloor = false, peelInside = false, top = false;
        var log = new List<string>();

        foreach (var step in program)
        {
            switch (step)
            {
                case SandwichStep.GetBread:
                    bread = true;
                    log.Add("Two slices of bread. Ready!");
                    break;
                case SandwichStep.PutBananaOnBread when !bread:
                    bananaOnFloor = true;
                    log.Add("No bread yet... the banana goes SPLAT on the floor.");
                    break;
                case SandwichStep.PutBananaOnBread:
                    bananaOnBread = true;
                    peelInside = !peeled;
                    log.Add(peeled ? "Peeled banana on the bread." : "Banana on the bread. Peel and all!");
                    break;
                case SandwichStep.PeelBanana when bananaOnBread:
                    log.Add("Peel the banana? It's already squished on the bread. Skipping!");
                    break;
                case SandwichStep.PeelBanana:
                    peeled = true;
                    log.Add("Banana peeled.");
                    break;
                case SandwichStep.PutBreadOnTop when !bread:
                    log.Add("Bread on top of... nothing?");
                    break;
                case SandwichStep.PutBreadOnTop:
                    top = true;
                    log.Add("Top slice on. Done!");
                    break;
            }
        }

        var result = !bread ? SandwichResult.NoBread
            : bananaOnFloor || !bananaOnBread ? SandwichResult.BananaOnFloor
            : peelInside ? SandwichResult.PeelInside
            : !top ? SandwichResult.MissingTop
            : SandwichResult.Perfect;
        return (result, log);
    }

    public static string Explain(SandwichResult result) => result switch
    {
        SandwichResult.Perfect => "Yum! A perfect banana sandwich.",
        SandwichResult.PeelInside => "Yuck! The banana went in with its peel still on.",
        SandwichResult.BananaOnFloor => "Splat! The banana ended up on the floor.",
        SandwichResult.MissingTop => "Hmm. The top slice of bread is missing.",
        SandwichResult.NoBread => "No bread, no sandwich!",
        _ => "",
    };
}
