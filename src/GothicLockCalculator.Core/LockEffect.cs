namespace GothicLockCalculator.Core;

public readonly record struct LockEffect(int Plate, int Delta)
{
    public LockEffect Inverse() => new(Plate, -Delta);
}
