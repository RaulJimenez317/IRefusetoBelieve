/// <summary>Continuous hold rule, independent of input and frame rate.</summary>
public sealed class TrapEscapeState
{
    public const float Duration = 5f;
    public float Progress { get; private set; }
    public bool Advance(bool held, float seconds)
    {
        Progress = held ? System.Math.Min(Duration, Progress + System.Math.Max(0, seconds)) : 0;
        return Progress >= Duration;
    }
}
