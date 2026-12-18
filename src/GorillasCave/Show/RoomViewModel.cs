using CommunityToolkit.Mvvm.ComponentModel;
using GorillasCave.Audio;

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

    protected void Play(Cue cue) => Cued?.Invoke(cue);
}
