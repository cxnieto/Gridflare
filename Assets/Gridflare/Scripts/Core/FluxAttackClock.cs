public class FluxAttackClock
{
    public const float Start = 45f, GateBonus = 5f, PadBonus = 2f;

    public float Left { get; private set; } = Start;
    public bool Over => Left <= 0f;

    public void Tick(float dt) { if (!Over) Left = Left - dt < 0f ? 0f : Left - dt; }
    public void Gate() { if (!Over) Left += GateBonus; }
    public void Pad() { if (!Over) Left += PadBonus; }
}
