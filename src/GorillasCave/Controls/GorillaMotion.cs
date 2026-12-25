using GorillasCave.Show;

namespace GorillasCave.Controls;

/// <summary>
/// Where the gorilla's body is, moment by moment, for each mood. Pure math so it can be tested and
/// frozen for screenshots. Offsets are in sprite pixels (multiply by the sprite's scale on screen).
/// </summary>
public static class GorillaMotion
{
    public const double CheerSeconds = 1.3;
    public const double OopsSeconds = 0.7;

    public static double Duration(GorillaMood mood) => mood switch
    {
        GorillaMood.Cheer => CheerSeconds,
        GorillaMood.Oops => OopsSeconds,
        GorillaMood.Facepalm or GorillaMood.Scratch => 1.6,
        GorillaMood.Dance or GorillaMood.Tumble or GorillaMood.Sweat => 1.5,
        _ => 0,
    };

    /// <summary>Body offset (dx, dy) in sprite pixels, <paramref name="seconds"/> after the mood started.</summary>
    public static (double X, double Y) Offset(GorillaMood mood, double seconds)
    {
        if (seconds < 0) seconds = 0;
        switch (mood)
        {
            case GorillaMood.Dance when seconds < 1.5:
                return (Math.Round(4 * Math.Sin(seconds * Math.PI * 4)), -Math.Round(6 * Math.Abs(Math.Sin(seconds * Math.PI * 4))));
            case GorillaMood.Tumble when seconds < 1.5:
                return (-Math.Round(5 * Math.Sin(seconds * Math.PI / 1.5)), -Math.Round(4 * Math.Sin(seconds * Math.PI / 1.5)));
            case GorillaMood.Sweat when seconds < 1.5:
                return (Math.Round(Math.Sin(30 * seconds)), 0);
            case GorillaMood.Cheer when seconds < CheerSeconds:
            {
                // Three happy hops, each a little lower than the last.
                const double hop = CheerSeconds / 3;
                int n = (int)(seconds / hop);
                double t = (seconds - n * hop) / hop;
                double height = 8 - n * 2;
                return (0, -Math.Round(height * 4 * t * (1 - t)));
            }
            case GorillaMood.Oops when seconds < OopsSeconds:
            {
                // A quick shake that settles down.
                double fade = 1 - seconds / OopsSeconds;
                return (Math.Round(Math.Sin(seconds * 45) * 3 * fade), 0);
            }
            default:
                return (0, 0);
        }
    }

    /// <summary>Standing still, the gorilla breathes: up one pixel for a beat every so often.</summary>
    public static double IdleBob(int frame) => frame % 8 < 4 ? 0 : -1;

    /// <summary>Stars pop around the gorilla while it's cheering.</summary>
    public static bool ShowsStars(GorillaMood mood, double seconds) => mood == GorillaMood.Cheer && seconds < CheerSeconds;
}
