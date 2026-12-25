using CommunityToolkit.Mvvm.ComponentModel;
using GorillasCave.Audio;
using CommunityToolkit.Mvvm.Input;

namespace GorillasCave.Show;

/// <summary>
/// Base for every room. A room is a short script of beats; the presenter's Next key calls <see cref="Advance"/>
/// to play the next beat, and the show only walks on once the room says it has nothing left.
/// Clicking around inside the room works too, and the two can be mixed freely.
/// </summary>
public abstract partial class RoomViewModel : ObservableObject
{
    /// <summary>The id from rooms.json, like "potions".</summary>
    public string Id { get; set; } = "";

    public string Name { get; set; } = "";

    public Act Chapter => Adventure.Chapter(Id);
    public Pace Pace { get; set; } = Pace.Extended;
    public int Level { get; set; }

    /// <summary>A short line in the footer telling the presenter what can be clicked right now.</summary>
    [ObservableProperty]
    public partial string Hint { get; set; } = "";

    /// <summary>Plays the next beat. Returns false when the room is finished and the show should move on.</summary>
    public abstract bool Advance();

    /// <summary>Puts the room back to its first beat.</summary>
    public abstract void Reset();

    /// <summary>Raised when something happens worth a sound (and a gorilla reaction): a good pick, a bad pick, a big idea.</summary>
    public event Action<Cue>? Cued;

    /// <summary>Called once the whole show is built, for rooms that talk about the other rooms (like the cave entrance).</summary>
    public virtual void Attach(IReadOnlyList<RoomViewModel> rooms)
    {
    }

    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasBallot))]
    public partial Ballot? Poll { get; protected set; }
    public bool HasBallot => Poll != null;

    protected void ClosePoll() => Poll = Poll?.Choice is string pick ? Ballot.Result(pick) : null;

    protected void Play(Cue cue) => Cued?.Invoke(cue);
}

/// <summary>One show of hands. A clicker reveal never invents an audience choice.</summary>
public sealed partial class Ballot(string gesture, string? first = null, string? second = null) : ObservableObject
{
    public string? First => first;
    public string? Second => second;
    public bool HasButtons => First != null;
    public string Banner => Choice == null ? $"Vote now!  {gesture}" : $"We chose  ·  {Choice}";

    [ObservableProperty, NotifyPropertyChangedFor(nameof(Banner))]
    public partial string? Choice { get; private set; }

    [RelayCommand]
    public void Choose(string choice) => Choice = choice;

    public static Ballot Result(string pick) => new("") { Choice = pick };
}
