namespace GorillasCave.Rooms.Logic;

[Flags]
public enum DrivingRule { None = 0, Red = 1, Stop = 2, Clear = 4, Right = 8, SpeedOnYellow = 16, Music = 32, OneWay = 64, Barriers = 128 }
public enum Signal { Green, Yellow, Red }

public sealed class CityDrive(DrivingRule rules)
{
    // Distances along the route, in map pixels. The car starts at (45,80).
    public const int Light = 125, Sign = 355, Turn = 585, South = 875,
        Crossing = 1105, West = 1335, North = 1480, School = 1825;
    private const int StopLine = 60;
    public int Distance { get; private set; }
    private const int SchoolLane = Turn + 145;
    private const int BarrierContact = Crossing + 40;
    private bool WrongShortcut => !rules.HasFlag(DrivingRule.OneWay);
    private bool ClosedShortcut => !WrongShortcut && !rules.HasFlag(DrivingRule.Barriers);
    public int Destination => WrongShortcut ? SchoolLane + 115 : ClosedShortcut ? Crossing + 145 + 115 : School;
    public bool Arrived => Distance == Destination;
    public bool WentWrongWay { get; private set; }
    public bool HitBarrier { get; private set; }
    private int _pause;
    public bool MusicEnabled => rules.HasFlag(DrivingRule.Music);
    public bool SpedOnYellow { get; private set; }
    public bool RanRed { get; private set; }
    public bool MissedStop { get; private set; }
    public bool TurnedOnRed { get; private set; }
    // Approach the first intersection slowly so each color is visible from the audience.
    public Signal FirstSignal => Distance < 22 || _firstReleased ? Signal.Green
        : Distance < 45 ? Signal.Yellow : Signal.Red;
    public Signal TurnSignal => Distance < Turn - 230 || _turnReleased ? Signal.Green
        : Distance < Turn - 130 ? Signal.Yellow : Signal.Red;
    private bool _firstReleased, _turnReleased;
    public string Message { get; private set; } = "Follow the dots. Will the robot obey the signs?";
    public Banana[] Bananas { get; } = [new(Sign), new(Turn), new(Crossing)];
    public bool Safe => Arrived && !WentWrongWay && !HitBarrier && !SpedOnYellow && !RanRed && !MissedStop && Bananas.All(b => !b.Flat);
    public (int X, int Y, int Angle) Car => PointAt(Distance);
    public (int X, int Y, int Angle) PointAt(int distance) => distance switch
    {
        < Turn => (45 + distance, 80, 0),
        >= SchoolLane when WrongShortcut => (630 - (distance - SchoolLane), 225, 180),
        >= Crossing + 145 when ClosedShortcut => (400 + distance - Crossing - 145, 225, 0),
        >= Crossing when ClosedShortcut => (400, 370 - (distance - Crossing), 270),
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
        if (_pause > 0) { _pause--; return; }
        foreach (var banana in Bananas)
            Violation |= banana.Move(Distance);
        if (Violation) Message = "Splat! A banana was still crossing!";

        // Pause after the first step into the shortcut so the audience hears the warning.
        if (Distance == SchoolLane && WrongShortcut)
        {
            Violation = WentWrongWay = true;
            Message = "Wrong way! The arrow points the other way!";
            _pause = 34;
        }
        if (Distance == BarrierContact && ClosedShortcut)
        {
            Violation = HitBarrier = true;
            Message = "Crash! The robot broke through the barrier!";
            _pause = 20;
        }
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
            case SchoolLane + StopLine:
                Message = "One way! Go around the block.";
                break;
            case West:
                Message = "Turn up here to reach the one-way school lane!";
                break;
        }
        _wait = 0;
        int speed = Distance < Light - StopLine ? 1 : 5;
        if (rules.HasFlag(DrivingRule.SpeedOnYellow) &&
            (FirstSignal == Signal.Yellow || TurnSignal == Signal.Yellow))
        {
            // Warn once per approach. Keep the car aligned with the stop lines.
            Violation = !_speeding;
            _speeding = SpedOnYellow = true;
            Message = "Yellow! The robot sped up. Can it stop in time?";
            speed *= 2;
        }
        else _speeding = false;
        Distance += speed;
    }

    private bool _speeding;
    private int _wait;
}
