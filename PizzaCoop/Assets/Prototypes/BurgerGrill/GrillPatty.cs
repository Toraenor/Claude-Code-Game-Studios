// PROTOTYPE - NOT FOR PRODUCTION
/// <summary>One patty: two sides, each with its own cook time. Plain C#.</summary>
public class GrillPatty
{
    public enum Stage { Raw, Cooked, Burnt }

    private readonly float[] _seconds = new float[2];
    private readonly float _cook, _burn, _doneRate;

    /// <summary>The side on the heat, 0 or 1.</summary>
    public int Down { get; private set; }
    /// <summary>Seconds left in the air; it does not cook meanwhile.</summary>
    public float AirLeft { get; private set; }

    public GrillPatty(float cook, float burn, float doneRate) { _cook = cook; _burn = burn; _doneRate = doneRate; }

    public Stage StageOf(int side) => _seconds[side] >= _burn ? Stage.Burnt : _seconds[side] >= _cook ? Stage.Cooked : Stage.Raw;
    public float SecondsOf(int side) => _seconds[side];
    public bool Ready => StageOf(0) == Stage.Cooked && StageOf(1) == Stage.Cooked;
    public bool Burnt => StageOf(0) == Stage.Burnt || StageOf(1) == Stage.Burnt;
    /// <summary>The hot side is cooked and the other still raw: now is the moment.</summary>
    public bool WantsFlip => AirLeft <= 0f && StageOf(Down) == Stage.Cooked && StageOf(1 - Down) == Stage.Raw;

    public void Tick(float dt)
    {
        if (AirLeft > 0f) { AirLeft = System.Math.Max(0f, AirLeft - dt); return; }
        _seconds[Down] += dt * (Ready ? _doneRate : 1f);
    }

    public void Flip(float airSeconds)
    {
        Down = 1 - Down;
        AirLeft = airSeconds;
    }
}
