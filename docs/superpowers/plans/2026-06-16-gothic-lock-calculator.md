# Gothic Lock Calculator Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a WPF calculator that finds valid Gothic 1 Remake lock-picking sequences from user-entered plate positions and move effects.

**Architecture:** Put all solver behavior in a .NET 8 core library covered by xUnit tests. Keep WPF as a thin shell that parses UI fields, calls the solver, and renders grouped move output plus the step-by-step state trace.

**Tech Stack:** .NET 8, WPF `net8.0-windows`, xUnit, C#.

---

### Task 1: Scaffold Solution

**Files:**
- Create: `GothicLockCalculator.sln`
- Create: `src/GothicLockCalculator/GothicLockCalculator.csproj`
- Create: `src/GothicLockCalculator.Core/GothicLockCalculator.Core.csproj`
- Create: `tests/GothicLockCalculator.Core.Tests/GothicLockCalculator.Core.Tests.csproj`

- [ ] Create solution and projects with `dotnet new`.
- [ ] Reference core from WPF and tests.
- [ ] Verify `dotnet build` succeeds before adding behavior.

### Task 2: Add Solver Tests

**Files:**
- Create: `tests/GothicLockCalculator.Core.Tests/LockSolverTests.cs`

- [ ] Add a test for the first six-plate puzzle where explicit move effects solve to all target `4`.
- [ ] Add a test for the second five-plate puzzle where the solver must avoid edge-blocking while finding a valid path.
- [ ] Add a test that grouped output collapses consecutive identical moves.
- [ ] Run tests and verify they fail because solver types are missing.

### Task 3: Implement Core Solver

**Files:**
- Create: `src/GothicLockCalculator.Core/LockMove.cs`
- Create: `src/GothicLockCalculator.Core/LockEffect.cs`
- Create: `src/GothicLockCalculator.Core/LockPuzzle.cs`
- Create: `src/GothicLockCalculator.Core/LockSolution.cs`
- Create: `src/GothicLockCalculator.Core/LockSolver.cs`
- Create: `src/GothicLockCalculator.Core/MoveEffectParser.cs`

- [ ] Implement immutable model types.
- [ ] Implement parser for effect tokens such as `1D, 4A`.
- [ ] Implement default move expansion for missing `D` and missing `A`.
- [ ] Implement BFS with intermediate range checks.
- [ ] Implement consecutive move grouping.
- [ ] Run tests and verify they pass.

### Task 4: Build WPF UI

**Files:**
- Modify: `src/GothicLockCalculator/App.xaml`
- Modify: `src/GothicLockCalculator/MainWindow.xaml`
- Modify: `src/GothicLockCalculator/MainWindow.xaml.cs`

- [ ] Add input fields for plate count, dynamic numbered initial positions, and effects.
- [ ] Add one row per plate with a `D/A` dropdown and four linked-movement boxes.
- [ ] Add buttons `Применить количество`, `Пример`, `Рассчитать`, and `Очистить`.
- [ ] Show grouped moves and a state trace.
- [ ] Show validation and no-solution errors in Russian.

### Task 5: Verify and Publish

**Files:**
- Produce: `build/publish/win-x64/GothicLockCalculator.exe`

- [ ] Run `dotnet test`.
- [ ] Run `dotnet build`.
- [ ] Run `dotnet publish` for `win-x64` self-contained output.
- [ ] Report executable path and verification results.
