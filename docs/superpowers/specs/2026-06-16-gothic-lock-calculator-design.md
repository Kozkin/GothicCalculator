# Gothic Lock Calculator Design

## Goal

Build a small Windows WPF utility named `Калькулятор замка Gothic 1 Remake` for calculating valid lock-picking move sequences from manually entered Gothic 1 Remake lock data.

## User Workflow

The user enters:

- plate count;
- initial pin positions after reset in separate numbered fields;
- move effects in a table where each zone has a `D/A` dropdown and up to four right-side cells for plates that move together with it, for example `4D`, `6A`.

Hole range is fixed to `1..7`. Target is fixed to `4`.

The user then clicks `Рассчитать` and receives a shortest valid move list. Consecutive identical moves are grouped, for example:

```text
2D x 3
2A
3D x 2
5A x 4
```

## Move Model

Each move has a source plate and a direction, `D` or `A`.

The UI allows explicit effects for either direction per zone. Each row has a zone number, a `D/A` dropdown, and four small cells for linked movements. The selected plate is always added automatically, so linked cells should not repeat it. For example, if zone 1 moves `D` and also moves plate 4 down, choose `D` in the row for zone 1 and enter only `4D` in the linked cells.

If a direction is not explicitly entered:

- missing or empty linked cells for `D` mean only the selected plate moves `D`;
- missing or empty linked cells for `A` mean the `A` move is auto-built as the inverse of the full `D` move for that plate;
- filled linked cells for `A` define an explicit alternate `A` move.

This keeps simple locks fast to enter, but supports cases where a blocked direction requires explicit alternate behavior.

## Solver

The solver uses breadth-first search over bounded lock states.

For each generated step, every plate must remain between the configured minimum and maximum hole. Moves that would put any plate outside the valid range are discarded immediately, so the returned path is safe against edge blocking.

The target state is every plate equal to the target hole.

For typical locks:

- 5 plates with 7 holes: `7^5 = 16807` states;
- 6 plates with 7 holes: `7^6 = 117649` states.

Both are small enough for interactive calculation.

## Architecture

The solution contains:

- `GothicLockCalculator.Core`: parsing, move model, BFS solver, result grouping;
- `GothicLockCalculator.Core.Tests`: xUnit tests for known puzzle behavior and edge protection;
- `GothicLockCalculator`: WPF app with a single main window.

The WPF app references the core library and does not contain solver logic.

## Build

Use .NET 8 WPF:

```powershell
dotnet build
dotnet test
dotnet publish .\src\GothicLockCalculator\GothicLockCalculator.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o .\build\publish\win-x64
```
