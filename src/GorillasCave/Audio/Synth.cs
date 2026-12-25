namespace GorillasCave.Audio;

/// <summary>
/// Renders synthesized cues and packaged driving sounds for the offline mixer.
/// </summary>
public static class Synth
{
    public const int SampleRate = 22050;

    /// <summary>Renders one sound as samples between -1 and 1 at <see cref="SampleRate"/>.</summary>
    /// <param name="seed">Changes the noise, so repeated crackles and steps don't sound identical.</param>
    public static float[] Render(Cue cue, int seed = 1)
    {
        var random = new Random(seed);
        return cue switch
        {
            Cue.Laugh => Laugh(),
            Cue.Siren => Siren(),
            Cue.CarRadio or Cue.Crash or Cue.WrongWay => Sample(cue.ToString()),
            Cue.Step => Step(random),
            Cue.Crackle => Crackle(random),
            Cue.Cheer => Notes([(72, 0.07), (76, 0.07), (79, 0.07), (84, 0.22)], 0.32f),
            Cue.Oops => Fizz(random),
            Cue.Idea => Chime(),
            Cue.Blip => Notes([(84, 0.035)], 0.18f),
            Cue.Rumble => Rumble(random),
            Cue.Treasure => Fanfare(random),
            _ => [],
        };
    }

    // Mono signed 16-bit little-endian PCM at the mixer rate.
    internal static float[] Sample(string cue)
    {
        using var stream = typeof(Synth).Assembly.GetManifestResourceStream($"GorillasCave.Audio.Samples.{cue}.pcm")
            ?? throw new InvalidOperationException($"Missing audio for {cue}");
        using var reader = new BinaryReader(stream);
        var samples = new float[stream.Length / 2];
        for (int i = 0; i < samples.Length; i++) samples[i] = reader.ReadInt16() / 32768f;
        return samples;
    }

    private static float[] Buffer(double seconds) => new float[(int)(seconds * SampleRate)];

    private static double Frequency(int midiNote) => 440 * Math.Pow(2, (midiNote - 69) / 12.0);

    /// <summary>A square wave softened a little so it doesn't buzz on big speakers.</summary>
    private static double Square(double phase) => Math.Tanh(4 * Math.Sin(2 * Math.PI * phase)) * 0.8;

    private static float[] Siren()
    {
        var samples = Buffer(0.9);
        double phase = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            double progress = (double)i / samples.Length;
            double hz = 900 - 330 * Math.Cos(2 * Math.Tau * progress);
            phase += hz / SampleRate;
            double envelope = Math.Min(1, Math.Min(progress * 50, (1 - progress) * 10));
            samples[i] = (float)(0.28 * envelope * Square(phase));
        }
        return samples;
    }

    private static float[] Laugh()
    {
        // Three voiced bursts in time with the bounces.
        var samples = Buffer(0.72);
        double phase = 0;
        int beat = (int)(SampleRate * 0.24);
        for (int i = 0; i < samples.Length; i++)
        {
            double t = (i % beat) / (double)beat;
            if (t >= 0.8) continue;
            double pitch = 185 - 15 * (i / beat) + 55 * Math.Sin(2 * Math.PI * t);
            phase += 2 * Math.PI * pitch / SampleRate;
            double voice = Math.Sin(phase) + 0.6 * Math.Sin(3 * phase) + 0.4 * Math.Sin(5 * phase);
            samples[i] = (float)(0.24 * voice * Math.Sin(Math.PI * t / 0.8));
        }
        return samples;
    }

    private static float[] Step(Random random)
    {
        var s = Buffer(0.09);
        double phase = 0, low = 0;
        for (int i = 0; i < s.Length; i++)
        {
            double t = (double)i / s.Length;
            double env = Math.Pow(1 - t, 3);
            phase += (110 - 60 * t) / SampleRate;
            low += 0.2 * (random.NextDouble() * 2 - 1 - low);
            s[i] = (float)((Math.Sin(2 * Math.PI * phase) * 0.7 + low * 0.5) * env * 0.55);
        }
        return s;
    }

    private static float[] Crackle(Random random)
    {
        // A cluster of two or three very short clicks, like a log popping.
        var s = Buffer(0.06 + random.NextDouble() * 0.05);
        int pops = 2 + random.Next(2);
        for (int p = 0; p < pops; p++)
        {
            int start = random.Next(s.Length / 2);
            int length = 40 + random.Next(120);
            double previous = 0;
            for (int i = 0; i < length && start + i < s.Length; i++)
            {
                double noise = random.NextDouble() * 2 - 1;
                double bright = noise - previous; // a crude high-pass keeps it crisp rather than hissy
                previous = noise;
                s[start + i] += (float)(bright * Math.Pow(1 - (double)i / length, 2) * 0.45);
            }
        }
        return s;
    }

    private static float[] Notes(IReadOnlyList<(int Note, double Seconds)> notes, float volume)
    {
        var s = Buffer(notes.Sum(n => n.Seconds) + 0.02);
        int at = 0;
        double phase = 0;
        foreach (var (note, seconds) in notes)
        {
            int length = (int)(seconds * SampleRate);
            double freq = Frequency(note);
            for (int i = 0; i < length && at + i < s.Length; i++)
            {
                double t = (double)i / length;
                double env = Math.Min(1, i / 60.0) * (1 - 0.6 * t);
                phase += freq / SampleRate;
                s[at + i] = (float)(Square(phase) * env * volume);
            }
            at += length;
        }
        // Fade the very end so it never clicks.
        for (int i = Math.Max(0, at - 200); i < at && i < s.Length; i++) s[i] *= (float)((at - i) / 200.0);
        return s;
    }

    private static float[] Fizz(Random random)
    {
        // A wobbly falling tone with hiss on top: the "wrong potion" fizz.
        var s = Buffer(0.45);
        double phase = 0;
        for (int i = 0; i < s.Length; i++)
        {
            double t = (double)i / s.Length;
            double freq = 420 * Math.Pow(0.35, t) * (1 + 0.04 * Math.Sin(2 * Math.PI * 18 * t * 0.45));
            phase += freq / SampleRate;
            double env = Math.Min(1, i / 80.0) * (1 - t);
            double hiss = (random.NextDouble() * 2 - 1) * 0.35 * (1 - t);
            s[i] = (float)((Square(phase) * 0.6 + hiss) * env * 0.3);
        }
        return s;
    }

    private static float[] Chime()
    {
        var s = Buffer(0.7);
        double a = Frequency(79), b = Frequency(86);
        for (int i = 0; i < s.Length; i++)
        {
            double time = (double)i / SampleRate;
            double first = Math.Sin(2 * Math.PI * a * time) * Math.Exp(-time * 6);
            double second = time < 0.12 ? 0 : Math.Sin(2 * Math.PI * b * time) * Math.Exp(-(time - 0.12) * 5);
            double attack = Math.Min(1, i / 40.0);
            s[i] = (float)((first + second) * attack * 0.28);
        }
        return s;
    }

    private static float[] Rumble(Random random)
    {
        var s = Buffer(0.7);
        double low = 0, lower = 0;
        for (int i = 0; i < s.Length; i++)
        {
            double t = (double)i / s.Length;
            low += 0.05 * (random.NextDouble() * 2 - 1 - low);
            lower += 0.05 * (low - lower);
            double env = Math.Min(1, t * 8) * Math.Pow(1 - t, 1.5);
            s[i] = (float)(lower * env * 5.5);
        }
        return s;
    }

    private static float[] Fanfare(Random random)
    {
        // Ta-da: three quick notes, a long bright one with a little vibrato, and sparkles on top.
        var tune = Notes([(67, 0.09), (72, 0.09), (76, 0.09), (79, 0.12), (76, 0.07)], 0.3f);
        var s = Buffer(1.5);
        Array.Copy(tune, s, Math.Min(tune.Length, s.Length));
        int start = tune.Length - 400;
        double phase = 0, freq = Frequency(84);
        for (int i = 0; start + i < s.Length; i++)
        {
            double time = (double)i / SampleRate;
            double env = Math.Min(1, i / 100.0) * Math.Exp(-time * 2.2);
            phase += freq * (1 + 0.012 * Math.Sin(2 * Math.PI * 6 * time)) / SampleRate;
            s[start + i] += (float)(Square(phase) * env * 0.3);
        }
        for (int sparkle = 0; sparkle < 9; sparkle++)
        {
            int at = start + random.Next(s.Length - start - 3000);
            double f = Frequency(91 + random.Next(8));
            for (int i = 0; i < 2500; i++)
            {
                double time = (double)i / SampleRate;
                s[at + i] += (float)(Math.Sin(2 * Math.PI * f * time) * Math.Exp(-time * 30) * 0.12);
            }
        }
        return s;
    }
}
