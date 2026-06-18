namespace GothicLockCalculator.Core;

public static class LockSolver
{
    public static LockSolution? Solve(LockPuzzle puzzle)
    {
        var moves = BuildMoves(puzzle);
        var start = new LockState(puzzle.InitialPositions);
        var startNode = new SearchNode(start.Key, null);
        var target = string.Join(",", Enumerable.Repeat(puzzle.TargetHole, puzzle.PlateCount));

        var queue = new PriorityQueue<SearchNode, MoveScore>();
        var bestScores = new Dictionary<SearchNode, MoveScore> { [startNode] = new(0, 0) };
        var previous = new Dictionary<SearchNode, (SearchNode PreviousNode, LockMove Move)>();
        var states = new Dictionary<string, LockState> { [start.Key] = start };

        queue.Enqueue(startNode, new MoveScore(0, 0));

        while (queue.TryDequeue(out var currentNode, out var currentScore))
        {
            if (!bestScores.TryGetValue(currentNode, out var bestScore) || currentScore.CompareTo(bestScore) != 0)
            {
                continue;
            }

            if (currentNode.StateKey == target)
            {
                return BuildSolution(startNode, currentNode, previous, states);
            }

            var current = states[currentNode.StateKey];
            foreach (var (move, effects) in moves)
            {
                var next = Apply(current, effects, puzzle.MinHole, puzzle.MaxHole);
                if (next is null)
                {
                    continue;
                }

                var nextNode = new SearchNode(next.Key, move);
                var nextScore = currentScore.Next(move, currentNode.LastMove);
                if (bestScores.TryGetValue(nextNode, out var knownScore) && nextScore.CompareTo(knownScore) >= 0)
                {
                    continue;
                }

                states[next.Key] = next;
                bestScores[nextNode] = nextScore;
                previous[nextNode] = (currentNode, move);
                queue.Enqueue(nextNode, nextScore);
            }
        }

        return null;
    }

    public static IReadOnlyDictionary<LockMove, IReadOnlyList<LockEffect>> BuildMoves(LockPuzzle puzzle)
    {
        var parsed = new Dictionary<LockMove, IReadOnlyList<LockEffect>>();

        foreach (var entry in puzzle.EffectsByMove)
        {
            ValidateMove(entry.Key, puzzle.PlateCount);
            parsed[entry.Key] = AddSelfEffectIfMissing(
                entry.Key,
                MoveEffectParser.Parse(entry.Value, puzzle.PlateCount));
        }

        for (var plate = 1; plate <= puzzle.PlateCount; plate++)
        {
            var dMove = LockMove.D(plate);
            if (!parsed.ContainsKey(dMove))
            {
                parsed[dMove] = [new LockEffect(plate, -1)];
            }

            var aMove = LockMove.A(plate);
            if (!parsed.ContainsKey(aMove))
            {
                parsed[aMove] = parsed[dMove].Select(effect => effect.Inverse()).ToArray();
            }
        }

        return parsed
            .OrderBy(entry => entry.Key.Plate)
            .ThenBy(entry => entry.Key.Direction == 'D' ? 0 : 1)
            .ToDictionary(entry => entry.Key, entry => entry.Value);
    }

    private static IReadOnlyList<LockEffect> AddSelfEffectIfMissing(LockMove move, IReadOnlyList<LockEffect> effects)
    {
        if (effects.Any(effect => effect.Plate == move.Plate))
        {
            return effects;
        }

        var result = new List<LockEffect>
        {
            new(move.Plate, move.Direction == 'D' ? -1 : 1),
        };
        result.AddRange(effects);
        return result;
    }

    private static LockState? Apply(LockState state, IReadOnlyList<LockEffect> effects, int minHole, int maxHole)
    {
        var positions = state.Positions.ToArray();
        foreach (var effect in effects)
        {
            positions[effect.Plate - 1] += effect.Delta;
        }

        if (positions.Any(position => position < minHole || position > maxHole))
        {
            return null;
        }

        return new LockState(positions);
    }

    private static LockSolution BuildSolution(
        SearchNode startNode,
        SearchNode targetNode,
        IReadOnlyDictionary<SearchNode, (SearchNode PreviousNode, LockMove Move)> previous,
        IReadOnlyDictionary<string, LockState> states)
    {
        var moves = new List<LockMove>();
        var trace = new List<LockState>();
        var node = targetNode;

        trace.Add(states[node.StateKey]);
        while (node != startNode)
        {
            var item = previous[node];
            moves.Add(item.Move);
            node = item.PreviousNode;
            trace.Add(states[node.StateKey]);
        }

        moves.Reverse();
        trace.Reverse();
        return new LockSolution(moves, trace);
    }

    private static void ValidateMove(LockMove move, int plateCount)
    {
        if (move.Plate < 1 || move.Plate > plateCount)
        {
            throw new ArgumentOutOfRangeException(nameof(move), $"Move plate must be inside 1..{plateCount}.");
        }

        if (move.Direction is not ('A' or 'D'))
        {
            throw new ArgumentException("Move direction must be A or D.", nameof(move));
        }
    }

    private readonly record struct SearchNode(string StateKey, LockMove? LastMove);

    private readonly record struct MoveScore(int Steps, int Groups) : IComparable<MoveScore>
    {
        public MoveScore Next(LockMove move, LockMove? previousMove)
        {
            var addsGroup = previousMove is null || previousMove.Value != move;
            return new MoveScore(Steps + 1, Groups + (addsGroup ? 1 : 0));
        }

        public int CompareTo(MoveScore other)
        {
            var stepsComparison = Steps.CompareTo(other.Steps);
            return stepsComparison != 0 ? stepsComparison : Groups.CompareTo(other.Groups);
        }
    }
}
