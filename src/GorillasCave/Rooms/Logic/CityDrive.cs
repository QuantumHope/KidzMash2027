namespace GorillasCave.Rooms.Logic;

[Flags]
public enum DrivingRule { None = 0, Red = 1, Stop = 2, Clear = 4, Right = 8 }
public enum Signal { Green, Yellow, Red }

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
    // Approach the first intersection slowly so each color is visible from the audience.
    public Signal FirstSignal => Distance < 22 || _firstReleased ? Signal.Green
        : Distance < 45 ? Signal.Yellow : Signal.Red;
    public Signal TurnSignal => Distance < Turn - 230 || _turnReleased ? Signal.Green
        : Distance < Turn - 130 ? Signal.Yellow : Signal.Red;
    private bool _firstReleased, _turnReleased;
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

    public bool Violation { get; private set; }

    public void Step()
    {
        Violation = false;
        if (Arrived) return;
        foreach (var banana in Bananas)
            Violation |= banana.Move(Distance);
        if (Violation) Message = "Splat! A banana was still crossing!";
        bool waitForClear = rules.HasFlag(DrivingRule.Clear);
        bool stop = rules.HasFlag(DrivingRule.Red);
        switch (Distance + StopLine)
        {
            case Light:
                if (stop && ++_wait < 42) { Message = "Red light! Waiting for green."; return; }
                _firstReleased = stop;
                Violation = RanRed = !stop;
                Message = stop ? "Green! Go straight." : "Oops! Straight through a red light!";
                break;
            case Sign:
                bool obey = rules.HasFlag(DrivingRule.Stop);
                if (obey && ++_wait < 18) { Message = "STOP sign! Make a full stop."; return; }
                if (waitForClear && !Bananas[0].Clear) { Message = "Wait for the banana to cross."; return; }
                Violation = MissedStop = !obey;
                Message = obey ? "Leaving the stop sign." : "The robot skipped the STOP rule!";
                break;
            case Turn:
                bool canTurnOnRed = stop && rules.HasFlag(DrivingRule.Right) && waitForClear;
                if (stop && ++_wait < (canTurnOnRed ? 18 : 60)) { Message = "Red light! Stop before turning."; return; }
                if (waitForClear && !Bananas[1].Clear) { Message = "Wait! The corner is busy."; return; }
                _turnReleased = stop && !canTurnOnRed;
                Violation = !stop;
                RanRed |= Violation;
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
        Distance += Distance < Light - StopLine ? 1 : 5;
    }

    private int _wait;
}
