using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GorillasCave.Show;

public sealed partial class ShowViewModel
{
    private readonly HashSet<int> _skipped = [];

    public bool IsSkipped(int index) => _skipped.Contains(index);

    internal IEnumerable<int> RouteFrom(int start) =>
        Enumerable.Range(start, Rooms.Count - start).Where(i => !IsSkipped(i));

    internal int After(int index) => RouteFrom(index + 1).FirstOrDefault(Rooms.Count);

    private void BackBefore(int index)
    {
        int previous = RouteFrom(0).LastOrDefault(i => i < index, -1);
        GoTo(previous < 0 ? 1 : RoomPosition(previous));
    }

    internal void ApplyRoute(WalkViewModel walk)
    {
        if (Current != walk || !walk.EditingRoute || !walk.CanApply) return;
        foreach (var stop in walk.Stops)
        {
            if (stop.Included) _skipped.Remove(stop.Index);
            else _skipped.Add(stop.Index);
            Rooms[stop.Index].Pace = walk.AreaPace;
        }
        walk.CancelRoute();
        int first = RouteFrom(walk.Stops[0].Index).First();
        if (first != walk.Index) WalkTo(first);
    }
}

public sealed partial class WalkViewModel
{
    public bool CanChoose => Chapter is Act.Chance or Act.Logic or Act.Mischief;
    [ObservableProperty] public partial bool EditingRoute { get; private set; }
    [ObservableProperty] public partial Pace AreaPace { get; private set; }
    [ObservableProperty] public partial IReadOnlyList<RouteStop> Stops { get; private set; } = [];
    public bool CanApply => Stops.Any(s => s.Included);
    public string RouteHint => !CanApply ? "Keep at least one room for the campfire." : AreaPace switch
    {
        Pace.Short => "Short   ·   Try the essentials and move on.",
        Pace.Standard => "Standard   ·   Leave time for a second try.",
        _ => "Extended   ·   Play the bonus challenges."
    };

    [RelayCommand]
    public void ChooseRoute()
    {
        if (!CanChoose || EditingRoute) return;
        Finish();
        AreaPace = Show.Rooms[Index].Pace;
        // Reopen a freshly shortened route without losing its skipped leading rooms.
        int start = Index;
        while (start > 0 && Show.IsSkipped(start - 1) && Show.Rooms[start - 1].Chapter == Chapter)
            start--;
        Stops = Enumerable.Range(start, Show.Rooms.Count - start)
            .Where(i => Show.Rooms[i].Chapter == Chapter)
            .Select(i => new RouteStop(this, i, !Show.IsSkipped(i))).ToList();
        RefreshRoute();
        EditingRoute = true;
    }

    [RelayCommand] public void CancelRoute() => EditingRoute = false;
    [RelayCommand] public void Apply() => Show.ApplyRoute(this);

    [RelayCommand]
    public void ChangeAreaPace()
    {
        AreaPace = ShowViewModel.NextPace(AreaPace);
        RefreshRoute();
    }

    internal void RefreshRoute()
    {
        OnPropertyChanged(nameof(CanApply));
        OnPropertyChanged(nameof(RouteHint));
    }
}

public sealed partial class RouteStop(WalkViewModel walk, int index, bool included) : ObservableObject
{
    public int Index => index;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Label), nameof(Door))]
    public partial bool Included { get; private set; } = included;

    public string Name => walk.Show.Rooms[Index].Name;
    public RoomPreview? Preview => RoomCatalog.Preview(walk.Show.Rooms[Index].Id);
    public string Door => Included ? "door_open" : "door";
    public string Label => $"{(Included ? "PLAY" : "SKIP")}    ·    {Name}";

    [RelayCommand]
    public void Toggle()
    {
        Included = !Included;
        walk.RefreshRoute();
    }
}
