using System.Text;

namespace GothicLockCalculator.Core;

public sealed class LockSolution
{
    public LockSolution(IReadOnlyList<LockMove> moves, IReadOnlyList<LockState> trace)
    {
        Moves = moves.ToArray();
        Trace = trace.ToArray();
        GroupedMoves = GroupConsecutiveMoves(Moves);
        FinalState = Trace.Count == 0 ? [] : Trace[^1].Positions;
    }

    public IReadOnlyList<LockMove> Moves { get; }

    public IReadOnlyList<GroupedMove> GroupedMoves { get; }

    public IReadOnlyList<LockState> Trace { get; }

    public IReadOnlyList<int> FinalState { get; }

    public static IReadOnlyList<GroupedMove> GroupConsecutiveMoves(IReadOnlyList<LockMove> moves)
    {
        var result = new List<GroupedMove>();
        foreach (var move in moves)
        {
            if (result.Count > 0 && result[^1].Move == move)
            {
                result[^1] = result[^1] with { Count = result[^1].Count + 1 };
            }
            else
            {
                result.Add(new GroupedMove(move, 1));
            }
        }

        return result;
    }

    public string FormatGroupedMoves()
    {
        if (GroupedMoves.Count == 0)
        {
            return "Замок уже в целевом положении.";
        }

        var builder = new StringBuilder();
        foreach (var groupedMove in GroupedMoves)
        {
            builder.Append(groupedMove.Move);
            if (groupedMove.Count > 1)
            {
                builder.Append(" x ");
                builder.Append(groupedMove.Count);
            }

            builder.AppendLine();
        }

        return builder.ToString().TrimEnd();
    }
}

public readonly record struct GroupedMove(LockMove Move, int Count);

public sealed class LockState
{
    public LockState(IReadOnlyList<int> positions)
    {
        Positions = positions.ToArray();
    }

    public IReadOnlyList<int> Positions { get; }

    public string Key => string.Join(",", Positions);

    public override string ToString() => string.Join(" ", Positions);
}
