namespace GorillasCave.Audio;

/// <summary>Every sound the app can make. They're all synthesized in code (see <see cref="Synth"/>), so there are no sound files.</summary>
public enum Cue
{
    /// <summary>A soft thump for each step while the gorilla walks between rooms.</summary>
    Step,
    /// <summary>One quiet pop of torch crackle. Played at random by the mixer as background.</summary>
    Crackle,
    /// <summary>A quick happy arpeggio: a right answer.</summary>
    Cheer,
    /// <summary>A falling fizz: a wrong answer or something going badly.</summary>
    Oops,
    /// <summary>A two-note chime for the big idea at the end of a room.</summary>
    Idea,
    /// <summary>A tiny tick, for reveals that happen one at a time.</summary>
    Blip,
    /// <summary>A low stony rumble for doors that grind open.</summary>
    Rumble,
    /// <summary>The fanfare when the treasure chest opens.</summary>
    Treasure,
    Laugh,
    Siren,
    CarRadio,
}
