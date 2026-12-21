public class DriftCombo
{
    public const float StepTime = 1.5f, Grace = 0.8f;
    public const int MaxMultiplier = 5;

    float chain, idle, raw;

    public int Multiplier { get; private set; } = 1;
    public int Current => (int)(raw * Multiplier);
    public bool Active => raw > 0f;

    public int Update(float dt, bool drifting, float slipDegrees, float speed)
    {
        if (drifting)
        {
            idle = 0f;
            chain += dt;
            raw += dt * slipDegrees * speed * 0.15f;
            Multiplier = 1 + (int)(chain / StepTime);
            if (Multiplier > MaxMultiplier) Multiplier = MaxMultiplier;
            return 0;
        }
        if (!Active) return 0;
        idle += dt;
        return idle >= Grace ? Bank() : 0;
    }

    public int Bank()
    {
        int banked = Current;
        Crash();
        return banked;
    }

    public void Crash()
    {
        raw = chain = idle = 0f;
        Multiplier = 1;
    }
}
