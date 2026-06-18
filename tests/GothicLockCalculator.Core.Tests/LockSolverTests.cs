using GothicLockCalculator.Core;

namespace GothicLockCalculator.Core.Tests;

public sealed class LockSolverTests
{
    [Fact]
    public void Solve_UsesInverseAMoves_WhenOnlyDEffectsAreProvided()
    {
        var puzzle = new LockPuzzle(
            plateCount: 6,
            minHole: 1,
            maxHole: 7,
            targetHole: 4,
            initialPositions: [5, 6, 1, 3, 2, 1],
            effectsByMove: new Dictionary<LockMove, string>
            {
                [LockMove.D(1)] = "4A",
                [LockMove.D(2)] = "4D, 6A",
                [LockMove.D(3)] = "6A",
                [LockMove.D(4)] = "2D, 6D",
                [LockMove.D(5)] = "2D, 6A",
                [LockMove.D(6)] = "4D",
            });

        var solution = LockSolver.Solve(puzzle);

        Assert.NotNull(solution);
        Assert.Equal([4, 4, 4, 4, 4, 4], solution.FinalState);
        Assert.All(solution.Trace, state => Assert.All(state.Positions, value => Assert.InRange(value, 1, 7)));
    }

    [Fact]
    public void Solve_AvoidsIntermediateEdgeBlocking()
    {
        var puzzle = new LockPuzzle(
            plateCount: 5,
            minHole: 1,
            maxHole: 7,
            targetHole: 4,
            initialPositions: [6, 3, 2, 1, 7],
            effectsByMove: new Dictionary<LockMove, string>
            {
                [LockMove.D(1)] = "4D",
                [LockMove.D(2)] = "5D",
                [LockMove.D(3)] = "5A",
                [LockMove.D(4)] = "5A",
                [LockMove.D(5)] = "",
            });

        var solution = LockSolver.Solve(puzzle);

        Assert.NotNull(solution);
        Assert.Equal([4, 4, 4, 4, 4], solution.FinalState);
        Assert.All(solution.Trace, state => Assert.All(state.Positions, value => Assert.InRange(value, 1, 7)));
    }

    [Fact]
    public void Solve_UsesExplicitAMove_WhenProvided()
    {
        var puzzle = new LockPuzzle(
            plateCount: 2,
            minHole: 1,
            maxHole: 7,
            targetHole: 4,
            initialPositions: [3, 5],
            effectsByMove: new Dictionary<LockMove, string>
            {
                [LockMove.D(1)] = "2D",
                [LockMove.A(1)] = "",
                [LockMove.D(2)] = "",
            });

        var solution = LockSolver.Solve(puzzle);

        Assert.NotNull(solution);
        Assert.Equal([4, 4], solution.FinalState);
        Assert.Contains(LockMove.A(1), solution.Moves);
    }

    [Fact]
    public void BuildMoves_AddsSelfEffect_WhenExplicitTextOnlyContainsLinkedPlates()
    {
        var puzzle = new LockPuzzle(
            plateCount: 2,
            minHole: 1,
            maxHole: 7,
            targetHole: 4,
            initialPositions: [5, 5],
            effectsByMove: new Dictionary<LockMove, string>
            {
                [LockMove.D(1)] = "2D",
            });

        var moves = LockSolver.BuildMoves(puzzle);

        Assert.Equal(
            [new LockEffect(1, -1), new LockEffect(2, -1)],
            moves[LockMove.D(1)]);
    }

    [Fact]
    public void Solve_SupportsFourLinkedMovements()
    {
        var puzzle = new LockPuzzle(
            plateCount: 6,
            minHole: 1,
            maxHole: 7,
            targetHole: 4,
            initialPositions: [7, 3, 2, 6, 2, 6],
            effectsByMove: new Dictionary<LockMove, string>
            {
                [LockMove.D(1)] = "2A, 3A, 5A, 6A",
                [LockMove.D(2)] = "",
                [LockMove.D(3)] = "6A",
                [LockMove.D(4)] = "5D, 6A",
                [LockMove.D(5)] = "4D",
                [LockMove.D(6)] = "4A",
            });

        var solution = LockSolver.Solve(puzzle);

        Assert.NotNull(solution);
        Assert.Equal([4, 4, 4, 4, 4, 4], solution.FinalState);
        Assert.All(solution.Trace, state => Assert.All(state.Positions, value => Assert.InRange(value, 1, 7)));
    }

    [Fact]
    public void GroupConsecutiveMoves_CollapsesOnlyAdjacentEqualMoves()
    {
        var grouped = LockSolution.GroupConsecutiveMoves(
            [LockMove.D(2), LockMove.D(2), LockMove.A(3), LockMove.D(2)]);

        Assert.Equal(
            [
                new GroupedMove(LockMove.D(2), 2),
                new GroupedMove(LockMove.A(3), 1),
                new GroupedMove(LockMove.D(2), 1),
            ],
            grouped);
    }

    [Fact]
    public void Solve_PrefersFewerMoveGroups_WhenShortestPathsHaveSameLength()
    {
        var puzzle = new LockPuzzle(
            plateCount: 6,
            minHole: 1,
            maxHole: 7,
            targetHole: 4,
            initialPositions: [1, 6, 1, 4, 7, 7],
            effectsByMove: new Dictionary<LockMove, string>
            {
                [LockMove.D(1)] = "6D",
                [LockMove.D(2)] = "6A",
                [LockMove.D(3)] = "6D",
                [LockMove.D(4)] = "",
                [LockMove.D(5)] = "",
                [LockMove.D(6)] = "",
            });

        var solution = LockSolver.Solve(puzzle);

        Assert.NotNull(solution);
        Assert.Equal(22, solution.Moves.Count);
        Assert.Equal(
            [
                new GroupedMove(LockMove.D(5), 3),
                new GroupedMove(LockMove.D(6), 6),
                new GroupedMove(LockMove.D(2), 2),
                new GroupedMove(LockMove.A(3), 3),
                new GroupedMove(LockMove.D(6), 5),
                new GroupedMove(LockMove.A(1), 3),
            ],
            solution.GroupedMoves);
    }
}
