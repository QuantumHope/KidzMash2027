using GorillasCave.Audio;

namespace GorillasCave.Tests;

public class SoundTests
{
    public static TheoryData<Cue> AllCues()
    {
        var data = new TheoryData<Cue>();
        foreach (var cue in Enum.GetValues<Cue>()) data.Add(cue);
        return data;
    }

    [Theory]
    [MemberData(nameof(AllCues))]
    public void Every_sound_is_short_audible_and_never_clips(Cue cue)
    {
        var samples = Synth.Render(cue);

        Assert.InRange(samples.Length, Synth.SampleRate / 100, Synth.SampleRate * 2);
        Assert.All(samples, s => Assert.InRange(s, -1f, 1f));
        Assert.True(samples.Max(Math.Abs) > 0.05f, $"{cue} is too quiet to hear");
    }

    [Fact]
    public void Same_seed_gives_the_same_sound_and_a_new_seed_a_different_one()
    {
        Assert.Equal(Synth.Render(Cue.Step, 3), Synth.Render(Cue.Step, 3));
        Assert.NotEqual(Synth.Render(Cue.Step, 3), Synth.Render(Cue.Step, 4));
    }

    private static short[] Mix(Mixer mixer, int samples = 2000)
    {
        var buffer = new short[samples];
        mixer.Render(buffer);
        return buffer;
    }

    [Fact]
    public void A_played_sound_comes_out_of_the_mixer()
    {
        var mixer = new Mixer { Ambient = false };
        mixer.Play(Synth.Render(Cue.Cheer));

        Assert.Contains(Mix(mixer), s => Math.Abs((int)s) > 1000);
    }

    [Fact]
    public void Muted_mixer_is_silent_even_with_the_torches_crackling()
    {
        var mixer = new Mixer { Muted = true };
        mixer.Play(Synth.Render(Cue.Treasure));

        Assert.All(Mix(mixer, Synth.SampleRate * 2), s => Assert.Equal(0, s));
    }

    [Fact]
    public void Loud_pileups_are_softened_not_wrapped_around()
    {
        var mixer = new Mixer { Ambient = false, Volume = 1 };
        for (int i = 0; i < 20; i++) mixer.Play(Synth.Render(Cue.Rumble), 1f);

        Assert.True(mixer.ActiveVoices <= Mixer.MaxVoices);
        Assert.All(Mix(mixer), s => Assert.InRange(s, (short)-32767, (short)32767));
    }

    [Fact]
    public void Volume_stays_between_zero_and_one()
    {
        var mixer = new Mixer { Volume = 3 };
        Assert.Equal(1f, mixer.Volume);
        mixer.Volume = -1;
        Assert.Equal(0f, mixer.Volume);
    }

    [Fact]
    public void Sounds_finish_and_free_their_voice()
    {
        var mixer = new Mixer { Ambient = false };
        var blip = Synth.Render(Cue.Blip);
        mixer.Play(blip);
        Mix(mixer, blip.Length + 10);

        Assert.Equal(0, mixer.ActiveVoices);
    }
}
