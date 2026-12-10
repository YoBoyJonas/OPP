# Castle Escape (team project, OPP course)

A university team project: a 2-player co-op game server (ASP.NET Core + SignalR, .NET 10) that applies all 23 GoF
patterns, split by person. Each pattern is defended live, so pattern code must be simple to read and explain.

## Map

- `docs/ARCHITECTURE.md`: projects, folders, tick, threading. `README.md`: how to run.
- `docs/STATE.md`: where work stands. `docs/tasks/`: multi-session task files.
- `docs/patterns/<Pattern>.md`: one doc per pattern. `docs/requirements/course_context.md`: the course rule per pattern.
- `docs/P2_ROADMAP.md`: where each P2 pattern plugs into the P1 code.

## Ownership

- Rapolas (this checkout's user): Abstract Factory, Builder, Prototype, Composite, Flyweight, Mediator.
- Jonas, Lukas and Justinas own the rest and push to `main` directly. Do not refactor their patterns unless a task says so.

## Commands

- Build: `dotnet build CastleEscape.sln -v q -nologo`
- Test: `dotnet test CastleEscape.sln -nologo` (Game.Tests and Server.Tests, about 15 s, no external services).
- After changing an endpoint or a contract: `UPDATE_OPENAPI=1 dotnet test tests/CastleEscape.Server.Tests --filter OpenApiExport`
  (bash syntax), then commit `docs/openapi.json`.

## Rules for new code

- Rapolas's new and rewritten files follow the global C# style (explicit constructors, block bodies, braces, one type
  per file, few lambdas). Teammates' files keep their own style; edit them minimally.
- No pattern frameworks or libraries: plain classes and interfaces, the most direct form of the pattern.
- Comments only where they explain *why*; a `[DesignPattern("Name", "Role")]` attribute marks each participant.
- Each pattern ships with: tests in `tests/CastleEscape.Game.Tests/Patterns/<Pattern>Tests.cs`, a demo
  (`IPatternDemo` in `src/CastleEscape.Game/PatternDemos/`), an entry in `PatternCatalog`, a controller action in
  `PatternsController`, and `docs/patterns/<Pattern>.md`.
- `bin/` and `obj/` are not tracked. Never `git add` them.
