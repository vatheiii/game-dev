// Distance uses Unity world units, matching the existing score calculation.
public sealed class ThemeProgress
{
    public const float TriggerDistance = 200f;
    public const float Duration = 5f;
    public float Progress { get; private set; }
    private bool started;

    public void Advance(float distance, float scaledDeltaTime)
    {
        started |= distance >= TriggerDistance;
        if (started && scaledDeltaTime > 0f)
            Progress = System.Math.Min(1f, Progress + scaledDeltaTime / Duration);
    }

    public void Reset()
    {
        started = false;
        Progress = 0f;
    }
}
