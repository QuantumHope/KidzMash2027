namespace GorillasCave.Rooms.Logic;

[Flags]
public enum DrivingRule { None = 0, Red = 1, Stop = 2, Clear = 4, Right = 8 }

public sealed class CityDrive(DrivingRule rules)
{
    // Distances along the route, in map pixels. The car starts at (45,80).
    public const int Light = 125, Sign = 355, Turn = 585, South = 875,
        Crossing = 1105, West = 1335, North = 1480, School = 1825;
    private const int StopLine = 60;
    public int Distance { get; private set; }
    public bool Arrived => Distance == School;
    public bool RanRed { get; private set; }
    public bool MissedStop { get; private set; }
    public bool TurnedOnRed { get; private set; }
    public bool FirstGreen { get; private set; }
    public bool TurnGreen { get; private set; }
    public string Message { get; private set; } = "Follow the dots to school!";
    public Banana[] Bananas { get; } = [new(Sign), new(Turn), new(Crossing)];
    public bool Safe => Arrived && !RanRed && !MissedStop && Bananas.All(b => !b.Flat);
    public (int X, int Y, int Angle) Car => PointAt(Distance);
    public static (int X, int Y, int Angle) PointAt(int distance) => distance switch
    {
        < Turn => (45 + distance, 80, 0),
        < South => (630, 80 + distance - Turn, 90),
        < West => (630 - (distance - South), 370, 180),
        < North => (170, 370 - (distance - West), 270),
        _ => (170 + distance - North, 225, 0)
    };

    public sealed class Banana(int position)
    {
        public int Position => position;
        public int Age { get; private set; }
        public bool Flat { get; private set; }
        public int Offset => Flat ? 0 : Math.Clamp((Age - 13) * 2, -26, 50);
        public bool Clear => Offset >= 36;

        internal bool Move(int distance)
        {
            if (Flat || distance < Position - StopLine) return false;
            Age++;
            Flat = Math.Abs(Position - distance) <= 30 && Math.Abs(Offset) <= 20;
            return Flat;
        }
    }

    public bool HitBanana { get; private set; }

    public void Step()
    {
        if (Arrived) return;
        HitBanana = false;
        foreach (var banana in Bananas)
            HitBanana |= banana.Move(Distance);
        if (HitBanana) Message = "Splat! A banana was still crossing!";
        bool waitForClear = rules.HasFlag(DrivingRule.Clear);
        bool stop = rules.HasFlag(DrivingRule.Red);
        switch (Distance + StopLine)
        {
            case Light:
                if (stop && ++_wait < 42) { Message = "Red light! Waiting for green."; return; }
                FirstGreen = stop;
                RanRed = !stop;
                Message = stop ? "Green! Go straight." : "Oops! Straight through a red light!";
                break;
            case Sign:
                bool obey = rules.HasFlag(DrivingRule.Stop);
                if (obey && ++_wait < 18) { Message = "STOP sign! Make a full stop."; return; }
                if (waitForClear && !Bananas[0].Clear) { Message = "Wait for the banana to cross."; return; }
                MissedStop = !obey;
                Message = obey ? "Leaving the stop sign." : "The robot skipped the STOP rule!";
                break;
            case Turn:
                bool canTurnOnRed = stop && rules.HasFlag(DrivingRule.Right) && waitForClear;
                if (stop && ++_wait < (canTurnOnRed ? 18 : 60)) { Message = "Red light! Stop before turning."; return; }
                if (waitForClear && !Bananas[1].Clear) { Message = "Wait! The corner is busy."; return; }
                TurnGreen = stop && !canTurnOnRed;
                TurnedOnRed = canTurnOnRed;
                Message = canTurnOnRed ? "All clear! Right on red is allowed here."
                    : stop ? "Green! Turn right." : "No stop before the turn!";
                break;
            case Crossing:
                if (waitForClear && !Bananas[2].Clear) { Message = "Someone's crossing! Wait until it's clear."; return; }
                Message = waitForClear ? "Everyone's across. On to school!" : "Watch the crosswalk!";
                break;
            case West:
                Message = "One more block to school!";
                break;
        }
        _wait = 0;
        Distance += 5;
    }

    private int _wait;
}
