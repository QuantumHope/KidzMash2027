namespace GorillasCave.Audio;

/// <summary>
/// Plays several sounds at once by adding them together, and keeps a quiet torch crackle going in the background.
/// The output (Windows waveOut or a Linux sound player) asks for the next chunk of samples with <see cref="Render"/>.
/// Safe to call from the UI thread and the audio thread at the same time.
/// </summary>
public sealed class Mixer
{
    /// <summary>Most voices at once; older ones are dropped so a burst of clicks can't pile up.</summary>
    public const int MaxVoices = 12;

    /// <summary>The loudest the app ever gets: well below full scale, since a projector room's speakers can be loud.</summary>
    public const float Headroom = 0.7f;

    private readonly object _lock = new();

    // Set from the UI thread, read on the sound thread.
    private volatile bool _muted;
    private volatile bool _ambient = true;
    private readonly List<Voice> _voices = [];
    private readonly Random _random;
    private int _untilCrackle;
    private float[]? _loop;
    private int _cursor;
    private float _musicGain;

    public void SetLoop(float[]? samples)
    {
        lock (_lock)
        {
            if (_loop == samples) return;
            _loop = samples is { Length: > 0 } ? samples : null;
            _cursor = 0;
            _musicGain = 0;
        }
    }

    private float _volume = 0.6f;

    public Mixer(int seed = 7)
    {
        _random = new Random(seed);
        // A few pre-rendered crackles, picked at random, so the background costs almost nothing.
        CrackleSounds = Enumerable.Range(1, 6).Select(i => Synth.Render(Cue.Crackle, i)).ToArray();
        _untilCrackle = Synth.SampleRate / 2;
    }

    private float[][] CrackleSounds { get; }

    /// <summary>0 to 1. Starts at 60%, which is comfortable on a laptop and not startling on a hall PA.</summary>
    public float Volume
    {
        get { lock (_lock) return _volume; }
        set { lock (_lock) _volume = Math.Clamp(value, 0f, 1f); }
    }

    public bool Muted { get => _muted; set => _muted = value; }

    /// <summary>Torch crackle in the background. On by default; it's quiet and only every second or two.</summary>
    public bool Ambient { get => _ambient; set => _ambient = value; }

    public int ActiveVoices { get { lock (_lock) return _voices.Count; } }

    public void Play(float[] samples, float gain = 1f)
    {
        if (samples.Length == 0) return;
        lock (_lock)
        {
            if (_voices.Count >= MaxVoices) _voices.RemoveAt(0);
            _voices.Add(new Voice(samples, gain));
        }
    }

    /// <summary>Fills <paramref name="output"/> with the next stretch of sound as 16-bit samples.</summary>
    public void Render(Span<short> output)
    {
        Span<float> mix = output.Length <= 4096 ? stackalloc float[output.Length] : new float[output.Length];
        mix.Clear();
        float volume;
        lock (_lock)
        {
            volume = _volume;
            if (_loop != null)
            {
                float target = _voices.Count > 0 ? 0.055f : 0.16f;
                for (int i = 0; i < mix.Length; i++)
                {
                    _musicGain += (target - _musicGain) * 0.0007f;
                    mix[i] = _loop[_cursor++] * _musicGain;
                    if (_cursor == _loop.Length) _cursor = 0;
                }
            }
            if (Ambient) ScheduleCrackles(output.Length);
            for (int v = _voices.Count - 1; v >= 0; v--)
            {
                var voice = _voices[v];
                int count = Math.Min(mix.Length, voice.Samples.Length - voice.Position);
                for (int i = 0; i < count; i++) mix[i] += voice.Samples[voice.Position + i] * voice.Gain;
                voice.Position += count;
                if (voice.Position >= voice.Samples.Length) _voices.RemoveAt(v);
            }
        }

        float gain = Muted ? 0 : volume * Headroom;
        for (int i = 0; i < output.Length; i++)
        {
            // Soft clip: several loud sounds at once get rounder, never harsh.
            float x = mix[i] * gain;
            float clipped = x / (1 + Math.Abs(x));
            output[i] = (short)(Math.Clamp(clipped * 1.6f, -1f, 1f) * short.MaxValue);
        }
    }

    private void ScheduleCrackles(int samples)
    {
        _untilCrackle -= samples;
        if (_untilCrackle > 0) return;
        var crackle = CrackleSounds[_random.Next(CrackleSounds.Length)];
        float gain = 0.12f + (float)_random.NextDouble() * 0.12f;
        if (_voices.Count >= MaxVoices) _voices.RemoveAt(0);
        _voices.Add(new Voice(crackle, gain));
        // Every 0.4 to 2 seconds, with the odd quick double-pop.
        _untilCrackle = (int)(Synth.SampleRate * (_random.NextDouble() < 0.2 ? 0.12 : 0.4 + _random.NextDouble() * 1.6));
    }

    private sealed class Voice(float[] samples, float gain)
    {
        public float[] Samples { get; } = samples;
        public float Gain { get; } = gain;
        public int Position { get; set; }
    }
}
