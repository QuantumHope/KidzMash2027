using GorillasCave.Show;

namespace GorillasCave.Rooms;

public sealed class DeductionViewModel : RoomViewModel
{
    public DeductionViewModel() => Reset();

    public override bool Advance() => false;

    public override void Reset() => Hint = "What other jobs use clues?";
}
