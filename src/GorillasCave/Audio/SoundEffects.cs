namespace GorillasCave.Audio;

/// <summary>What the show uses to make a sound. Tests swap in a recorder; the app plugs in the real speakers.</summary>
public interface ISoundPlayer
{
    void Play(Cue cue);
    void Score(Show.Act? act) { }
    void KeyFanfare() { }

    /// <summary>The S key flips this. Muting also stops the torch crackle.</summary>
    bool Muted { get; set; }

    /// <summary>0 to 1. The minus and plus keys step it.</summary>
    double Volume { get; set; }

    /// <summary>False when no speakers were found, so the S key can say so instead of claiming the sound is on.</summary>
    bool HasOutput => true;
}

/// <summary>Plays nothing. The default, so tests and screenshots stay silent.</summary>
public sealed class SilentPlayer : ISoundPlayer
{
    private double _volume = 0.6;

    public void Play(Cue cue) { }

    public bool Muted { get; set; }

    public double Volume { get => _volume; set => _volume = Math.Clamp(value, 0, 1); }
}

/// <summary>
/// The real thing: renders each cue once, then plays it through the <see cref="Mixer"/> and out of the speakers.
/// Footsteps and crackles get a few variations so they don't sound like a loop.
/// </summary>
public sealed class SoundEffects : ISoundPlayer, IDisposable
{
    private static readonly Dictionary<Cue, float> Gains = new()
    {
        [Cue.Step] = 0.7f,
        [Cue.Blip] = 0.8f,
    };

    private readonly Dictionary<Cue, float[][]> _sounds;
    private readonly SoundOutput? _output;
    private int _turn;
    private readonly Dictionary<Show.Act, float[]> _music = [];
    private readonly float[] _key = Synth.Sample("Key");

    public void Score(Show.Act? act)
    {
        if (act == null) { Mixer.SetLoop(null); return; }
        if (!_music.TryGetValue(act.Value, out var samples))
            _music.Add(act.Value, samples = Synth.Sample(act.Value.ToString()));
        Mixer.SetLoop(samples);
    }

    public void KeyFanfare() => Mixer.Play(_key, 0.6f);

    public SoundEffects(bool muted = false, Action<string>? log = null)
    {
        Mixer = new Mixer { Muted = muted };
        _sounds = Enum.GetValues<Cue>().ToDictionary(
            cue => cue,
            cue => cue is Cue.Step or Cue.Crackle
                ? Enumerable.Range(1, 4).Select(seed => Synth.Render(cue, seed)).ToArray()
                : [Synth.Render(cue)]);
        _output = SoundOutput.Start(Mixer, log);
    }

    public Mixer Mixer { get; }

    /// <summary>False when no sound device was found; the show runs silently.</summary>
    public bool HasOutput => _output is not null;

    public bool Muted { get => Mixer.Muted; set => Mixer.Muted = value; }

    public double Volume { get => Mixer.Volume; set => Mixer.Volume = (float)value; }

    public void Play(Cue cue)
    {
        var options = _sounds[cue];
        Mixer.Play(options[_turn++ % options.Length], Gains.GetValueOrDefault(cue, 1f));
    }

    public void Dispose() => _output?.Dispose();
}
