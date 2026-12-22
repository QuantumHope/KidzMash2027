using System.Collections.ObjectModel;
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
    public static readonly TimeSpan RevealGap = TimeSpan.FromMilliseconds(450);

    private DispatcherTimer? _timer;

    public EntranceViewModel() => Reset();

    public ObservableCollection<DangerCard> Dangers { get; } = [];

    [ObservableProperty] public partial string Headline { get; set; } = "";
    [ObservableProperty] public partial string Detail { get; set; } = "";
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowReadyButton))]
    public partial bool IsPeeking { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowReadyButton))]
    public partial bool IsReady { get; set; }

    public bool ShowReadyButton => IsPeeking && !IsReady;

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
    private void Peek()
    {
        if (IsPeeking) return;
        IsPeeking = true;
        Headline = "What's waiting inside?";
        Detail = "Look out for...";
        Hint = "";
        foreach (var d in Dangers) d.IsRevealed = false;

        if (Dangers.Count == 0)
        {
            FinishReveal();
            return;
        }

        _timer?.Stop();
        _timer = new DispatcherTimer { Interval = RevealGap };
        _timer.Tick += (_, _) => RevealNext();
        _timer.Start();
        RevealNext();
    }

    private void RevealNext()
    {
        var next = Dangers.FirstOrDefault(d => !d.IsRevealed);
        if (next is null)
        {
            FinishReveal();
            return;
        }
        next.IsRevealed = true;
        Play(Cue.Blip);
        if (AllRevealed) FinishReveal();
    }

    public void ShowDangers()
    {
        IsPeeking = true;
        IsReady = false;
        FinishReveal();
    }

    private void FinishReveal()
    {
        _timer?.Stop();
        foreach (var d in Dangers) d.IsRevealed = true;
        Headline = Dangers.Count == 0 ? "Twisty tunnels and tricky puzzles!" : "Yikes! That's a lot of danger.";
        Detail = "Gorilla: Bet you can't get my Golden Banana!";
        Hint = "Press Next when the room is ready";
    }

    [RelayCommand]
    private void GetReady()
    {
        if (!IsPeeking) Peek();
        if (IsRevealing) FinishReveal();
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
