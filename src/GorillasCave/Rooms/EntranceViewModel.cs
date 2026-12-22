using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GorillasCave.Audio;
using GorillasCave.Show;

namespace GorillasCave.Rooms;

/// <summary>
/// Cave Entrance: sets up the story before the first puzzle.
/// Beats: welcome (the Golden Banana is deep inside), then the dangers ahead appear one by one,
/// then "Are you ready?". The dangers come from the rooms switched on in rooms.json, in show order.
/// </summary>
public sealed partial class EntranceViewModel : RoomViewModel
{
    private const int CardGapMs = 450;
    private const int WalkMs = 2700;
    private const int LookMs = 450;
    private const int LaughMs = 900;

    private DispatcherTimer? _timer;

    public EntranceViewModel() => Reset();

    public ObservableCollection<DangerCard> Dangers { get; } = [];

    [ObservableProperty] public partial string Headline { get; set; } = "";
    [ObservableProperty] public partial string Detail { get; set; } = "";
    [ObservableProperty] public partial bool IsPeeking { get; set; }
    [ObservableProperty] public partial bool IsReady { get; set; }
    [ObservableProperty] public partial bool IsWalking { get; set; }
    [ObservableProperty] public partial double HeroesLeft { get; set; }
    [ObservableProperty] public partial string GorillaSprite { get; set; } = "gorilla_down";
    [ObservableProperty] public partial double GorillaTop { get; set; } = 455;

    public bool IsRevealing => _timer is { IsEnabled: true };

    public bool AllRevealed => Dangers.All(d => d.IsRevealed);

    public override void Attach(IReadOnlyList<RoomViewModel> rooms)
    {
        Dangers.Clear();
        foreach (var room in rooms)
        {
            if (room == this || RoomCatalog.Preview(room.Id) is not { } preview) continue;
            if (Dangers.Any(d => d.Sprite == preview.Sprite)) continue;
            Dangers.Add(new DangerCard(preview.Sprite, preview.Line, preview.Scale, preview.Recolor));
        }
    }

    public override bool Advance()
    {
        if (!IsPeeking)
        {
            Peek();
            return true;
        }
        if (IsRevealing)
        {
            FinishReveal();
            return true;
        }
        if (!IsReady)
        {
            GetReady();
            return true;
        }
        return false;
    }

    [RelayCommand]
    private void Peek() => ShowDangers(animate: true);

    public void ShowDangers(bool animate)
    {
        _timer?.Stop();
        IsPeeking = true;
        IsReady = false;
        if (!animate)
        {
            FinishReveal();
            return;
        }

        Headline = "What's waiting inside?";
        Detail = "Look out for...";
        Hint = "";
        foreach (var d in Dangers) d.IsRevealed = false;

        var clock = Stopwatch.StartNew();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) };
        _timer.Tick += (_, _) => UpdateEntrance(clock.ElapsedMilliseconds);
        _timer.Start();
        UpdateEntrance(0);
    }

    internal void UpdateEntrance(long elapsedMs)
    {
        if (!IsRevealing) return;
        for (int i = 0; i < Dangers.Count && i * CardGapMs <= elapsedMs; i++)
        {
            if (Dangers[i].IsRevealed) continue;
            Dangers[i].IsRevealed = true;
            Play(Cue.Blip);
        }

        // Keep the party walking until the last card, even with the spare room enabled.
        int arrival = Math.Max(WalkMs, (Dangers.Count - 1) * CardGapMs);
        IsWalking = elapsedMs < arrival;
        HeroesLeft = Math.Round(-270 + 710 * Math.Min(1, (double)elapsedMs / arrival));
        long laugh = elapsedMs - arrival - LookMs;
        if (laugh >= LaughMs)
        {
            FinishReveal();
            return;
        }

        GorillaSprite = IsWalking ? "gorilla_down" : laugh < 0 ? "gorilla_a" : "gorilla_laugh";
        // Three short hops in time with the laugh.
        GorillaTop = 455 - (laugh < 0 ? 0 : Math.Round(9 * Math.Abs(Math.Sin(3 * Math.PI * laugh / LaughMs))));
    }

    private void FinishReveal()
    {
        _timer?.Stop();
        IsWalking = false;
        HeroesLeft = 440;
        GorillaSprite = "gorilla_laugh";
        GorillaTop = 455;
        foreach (var d in Dangers) d.IsRevealed = true;
        Headline = Dangers.Count == 0 ? "Twisty tunnels and tricky puzzles!" : "Yikes! That's a lot of danger.";
        Detail = "Gorilla: Bet you can't get my Golden Banana!";
        Hint = "Press Next when the room is ready";
    }

    private void GetReady()
    {
        IsReady = true;
        Headline = "Follow my torch, adventurers!";
        Detail = "Wizard Matthew-Hope: Shout READY if you can outwit him!";
        Hint = "Press Next to enter the cave";
        Play(Cue.Cheer);
    }

    public override void Reset()
    {
        _timer?.Stop();
        foreach (var d in Dangers) d.IsRevealed = false;
        IsWalking = false;
        IsPeeking = false;
        IsReady = false;
        Headline = "Welcome, adventurers!";
        Detail = "Deep in this cave sits the Golden Banana. To reach it, we'll have to get past everything inside.";
        Hint = "Press Next to peek inside";
    }
}

/// <summary>One danger shown at the entrance: a picture and a short line.</summary>
public sealed partial class DangerCard(string sprite, string line, int scale, string? recolor) : ObservableObject
{
    public string Sprite { get; } = sprite;
    public string Line { get; } = line;
    public int Scale { get; } = scale;
    public string? Recolor { get; } = recolor;

    [ObservableProperty] public partial bool IsRevealed { get; set; }
}
