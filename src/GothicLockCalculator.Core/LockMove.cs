namespace GothicLockCalculator.Core;

public readonly record struct LockMove(int Plate, char Direction)
{
    public static LockMove D(int plate) => new(plate, 'D');

    public static LockMove A(int plate) => new(plate, 'A');

    public LockMove Inverse() => new(Plate, Direction == 'D' ? 'A' : 'D');

    public override string ToString() => $"{Plate}{Direction}";
}
