using CommunityToolkit.Mvvm.ComponentModel;

namespace GorillasCave.Show;

/// <summary>
/// Base for every room. A room is a short script of beats; the presenter's Next key calls <see cref="Advance"/>
/// to play the next beat, and the show only walks on once the room says it has nothing left.
/// Clicking around inside the room works too, and the two can be mixed freely.
/// </summary>
public abstract partial class RoomViewModel : ObservableObject
{
    public string Name { get; set; } = "";

    public int Level { get; set; }

    /// <summary>A short line in the footer telling the presenter what can be clicked right now.</summary>
    [ObservableProperty]
    public partial string Hint { get; set; } = "";

    /// <summary>Plays the next beat. Returns false when the room is finished and the show should move on.</summary>
    public abstract bool Advance();

    /// <summary>Puts the room back to its first beat.</summary>
    public abstract void Reset();
}
