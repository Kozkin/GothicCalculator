namespace GothicLockCalculator.Core;

public sealed class LockPuzzle
{
    public LockPuzzle(
        int plateCount,
        int minHole,
        int maxHole,
        int targetHole,
        IReadOnlyList<int> initialPositions,
        IReadOnlyDictionary<LockMove, string> effectsByMove)
    {
        if (plateCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(plateCount), "Plate count must be positive.");
        }

        if (minHole >= maxHole)
        {
            throw new ArgumentException("Minimum hole must be lower than maximum hole.");
        }

        if (targetHole < minHole || targetHole > maxHole)
        {
            throw new ArgumentOutOfRangeException(nameof(targetHole), "Target hole must be inside configured range.");
        }

        if (initialPositions.Count != plateCount)
        {
            throw new ArgumentException("Initial positions count must match plate count.", nameof(initialPositions));
        }

        foreach (var position in initialPositions)
        {
            if (position < minHole || position > maxHole)
            {
                throw new ArgumentOutOfRangeException(nameof(initialPositions), "Initial positions must be inside configured range.");
            }
        }

        PlateCount = plateCount;
        MinHole = minHole;
        MaxHole = maxHole;
        TargetHole = targetHole;
        InitialPositions = initialPositions.ToArray();
        EffectsByMove = new Dictionary<LockMove, string>(effectsByMove);
    }

    public int PlateCount { get; }

    public int MinHole { get; }

    public int MaxHole { get; }

    public int TargetHole { get; }

    public IReadOnlyList<int> InitialPositions { get; }

    public IReadOnlyDictionary<LockMove, string> EffectsByMove { get; }
}
