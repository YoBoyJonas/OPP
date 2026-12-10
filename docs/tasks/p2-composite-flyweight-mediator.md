# Task: P2 Composite, Flyweight, Mediator (Rapolas)

Goal: add the last three P2 patterns to the real game, each in its most direct textbook form, easy to read and to
explain at the defence. The course rule per pattern is in `docs/requirements/course_context.md`; the planned seams are
in `docs/P2_ROADMAP.md`.

## Run (main session)

1. `bash .claude/workflows/p2-status.sh` prints a JSON array of ticked step ids (read from every branch below).
2. Launch `Workflow` with `scriptPath: .claude/workflows/p2-composite-flyweight-mediator.js` and that array as `args`
   (a real JSON array, not a string). End the turn; do not poll.
3. When it returns, relay its summary in at most 8 bullets. Do not read diffs or test output yourself.
4. Do not merge into `main` and do not push: Rapolas reviews the branch first.

## Layout

| What | Where |
|---|---|
| Integration branch (main checkout) | `task/p2-composite-flyweight-mediator` in `C:/Users/rapol/Desktop/OPP/OPP` |
| Lane C (Composite) | branch `lane/composite`, worktree `C:/Users/rapol/Desktop/OPP/wt-composite` |
| Lane F (Flyweight) | branch `lane/flyweight`, worktree `C:/Users/rapol/Desktop/OPP/wt-flyweight` |
| Lane M (Mediator) | branch `lane/mediator`, worktree `C:/Users/rapol/Desktop/OPP/wt-mediator` |

Lanes run in parallel; each lane merges into the integration branch when its steps are done (one merge at a time).
Then I1 and R1 run in the main checkout.

## Shared rules for every step

- Read `AGENTS.md` first. Rapolas's new files follow the global C# style: block-scoped namespaces, explicit
  constructors assigning `private readonly` fields, block bodies, braces on every `if`/`foreach`, plain loops, one
  type per file. Files you only touch in passing keep their existing style.
- Simplest correct form of the pattern. No frameworks, no generic "pattern infrastructure", no speculative options.
  Names say what things are in game terms. A reader should follow each class in one pass.
- Comments: none that restate code. One short XML summary per public type is fine. Mark each participant with
  `[DesignPattern("<Pattern>", "<Role>")]` (see `src/CastleEscape.Game/Patterns/DesignPatternAttribute.cs`).
- Test-first for new logic: xUnit tests in `tests/CastleEscape.Game.Tests/Patterns/<Pattern>Tests.cs`.
- Done check for every code step: `dotnet build CastleEscape.sln -v q -nologo` with 0 errors and
  `dotnet test CastleEscape.sln -nologo` all green, except the known pre-existing failure
  `PatternEndpointTests.EveryDemo_HasAWorkingEndpoint(chain-of-responsibility)` (404, fixed in I1). Quote the counts.
- Lane steps do NOT touch the shared registration files: `PatternCatalog.cs`, `PatternDemoCatalog` in
  `IPatternDemo.cs`, `PatternsController.cs`, `docs/openapi.json`, `docs/patterns/README.md`, `docs/ARCHITECTURE.md`,
  `docs/STATE.md`. I1 does those. Exception: lane C may change the preview contract and must then regenerate
  `docs/openapi.json` (see C1).
- Commit with a short message, no AI attribution of any kind (no `Co-Authored-By`, no session link). Tick your step in
  this file in the same commit. Never stage `bin/` or `obj/`.

## Lane C: Composite (map regions)

- [x] **C1** (default model) Composite over the level map.
  - Component `IMapArea` (`Name`, `int TileCount()`, `bool Contains(GridPos)`), leaf `TileArea` (one tile),
    composite `MapRegion` (named, holds child `IMapArea`s, `Add`, `Remove`, `Children`). Put them in
    `src/CastleEscape.Game/World/Regions/`.
  - Safety variant is the code's default: `Add`/`Remove`/`Children` exist only on `MapRegion`.
  - `LevelRegions.Build(LevelState level)` (same folder) turns a finished level into a tree: root "Level" with
    child regions "Water" and "Pits" (one sub-region per connected patch, flood fill over `Grid.Neighbours`, then one
    `TileArea` per tile) and "Exit" (the door tile and exit tiles). Built from the grid, so it works for both the
    procedural and the preset builder without touching them.
  - Real use: `LevelPreviewer` adds the region tree to the preview (`GET /api/levels/{index}/preview`): a new
    `PreviewRegionDto(string Name, int TileCount, PreviewRegionDto[] Children)` in
    `src/CastleEscape.Contracts/Content/LevelPreview.cs` and a `Regions` field on `LevelPreviewResponse`. Regenerate
    `docs/openapi.json` (command in `AGENTS.md`).
  - Transparency switch (course rule: switch transparency and safety at the defence): add
    `ITransparentMapArea : IMapArea` that also declares `Add`/`Remove`/`Children`; `MapRegion` implements it and
    `TransparentTileArea : TileArea, ITransparentMapArea` throws `InvalidOperationException` from `Add`/`Remove` and
    returns no children. The game uses the safe types; the demo shows both (default, confirm in the morning: if a
    simpler way to show both variants exists without duplicating logic, take it and note it here).
  - Demo `CompositeDemo` (`Key => "composite"`, option `mode` = `Safe`|`Transparent`) in
    `src/CastleEscape.Game/PatternDemos/CompositeDemo.cs`: builds the tutorial level's regions, prints the tree with
    tile counts, then shows what each variant does when a client tries to add a child to a tile (safe: the client
    must check `is MapRegion`; transparent: the call compiles and throws). Do not register it (I1 does).
  - Tests: tile counts sum correctly through nested regions, `Contains` works through the tree, preset level gives
    the expected water/pit patches, transparent leaf throws on `Add`, preview response contains regions.

- [x] **C2** (sonnet) `docs/patterns/Composite.md`, same shape as the other docs in `docs/patterns/` (problem, why
  the pattern fits, Mermaid class diagram, key code, how the course rule is met, likely defence change requests).
  Include: the safety vs transparency trade-off with the exact code change to switch, and **Composite vs
  Decorator** (both wrap a common interface; Composite fans out to many children to treat a whole like a part,
  Decorator wraps exactly one object to add behaviour; point at the live Decorator in `src/CastleEscape.Game/Powers/`).

## Lane F: Flyweight (shared tiles)

- [x] **F1** (default model) Flyweight for grid tiles.
  - `Tile` (flyweight) keeps only intrinsic state: `Terrain` and `Obstacle`. Position is extrinsic: it is the grid
    cell, never stored in the tile. Rewrite `src/CastleEscape.Game/World/Tile.cs` in the global style.
  - `TileFactory` (flyweight factory, `src/CastleEscape.Game/World/TileFactory.cs`): `Tile Get(TerrainKind, Obstacle?)`
    returns one shared instance per (terrain, obstacle reference), from a dictionary; `int Count` for evidence.
  - `Grid` (client) owns one `TileFactory` and uses it in the constructor and `SetTile`; `Copy()` shares the same
    factory and tiles (they are immutable). No global static cache: obstacles are new objects per level, so a static
    cache would grow for the server's lifetime. Update the "one object per cell" test in
    `tests/CastleEscape.Game.Tests/World/WorldModelTests.cs` to the new behaviour and the comments in `Grid.cs`.
  - Demo `FlyweightDemo` (`Key => "flyweight"`, options `width`, `height`, default a large grid such as 200x200)
    in `src/CastleEscape.Game/PatternDemos/FlyweightDemo.cs`. Course rule: measure performance and memory. Fill the
    same layout twice: naive (`new Tile(...)` per cell into a plain `Tile[,]`) and through `TileFactory`. Report for
    each: distinct tile objects (count with `ReferenceEqualityComparer`), allocated bytes
    (`GC.GetAllocatedBytesForCurrentThread`, warm-up first, as `ProxyDemo` in `P2PatternDemos.cs` does) and elapsed
    time (`Stopwatch`). Do not register it (I1 does).
  - Tests: a floor grid holds one distinct tile, same terrain+obstacle returns the same instance, different obstacle
    returns a different one, `Copy()` shares instances, the demo's flyweight run allocates fewer bytes than the naive
    run. Existing generation, prototype and gameplay tests stay green.

- [x] **F2** (sonnet) `docs/patterns/Flyweight.md` (same shape as the other docs): intrinsic vs extrinsic state in this
  game, the factory, why the cache lives per grid, and a measurement table filled from an actual demo run
  (`dotnet run --project src/CastleEscape.PatternDemos -- flyweight` will not list it until I1; call the demo from a
  test or a scratch console call, and state the machine and grid size).

## Lane M: Mediator (levers, door, exit)

- [x] **M1** (default model) Turn `ExitMechanism` into a Mediator.
  - Interface `IExitMediator` with one method per thing a colleague can report, e.g. `LeverChanged(Lever)` and
    `ExitOccupancyChanged(ExitZone)`. Concrete `ExitMediator` (replaces `ExitMechanism`; keep the public behaviour:
    DOOR-1, DOOR-2, D1 latch/hold, D2, all events, both `DoorMode`s).
  - Colleagues (each knows only the mediator, never another colleague): `Lever` (reports when it becomes active or
    inactive), `ExitDoor` (`Open()`/`Close()`, told by the mediator), and a new `ExitZone` (the exit tiles and which
    players stand on them, `src/CastleEscape.Game/World/ExitZone.cs`). Course rule: mediates between at least 3
    different classes.
  - Wiring: `GameWorld.BeginLevel` creates the mediator, which registers itself with the level's levers, door and exit
    zone. Watch the Prototype clone (`LevelState.DeepClone`/`ShallowClone`, `Entity.CloneEntity`) and the Memento
    (`CapturePlayersOnExit`/`RestorePlayersOnExit` used by `GameWorld`): a restarted or restored level must be wired to
    its own mediator. `GameSession.TickPlaying` keeps one or two calls into the mediator.
  - Keep the edit to teammates' files (`GameSession.cs`, `GameWorld.cs`, the Visitor/Memento code) minimal.
  - Demo `MediatorDemo` (`Key => "mediator"`) in `src/CastleEscape.Game/PatternDemos/MediatorDemo.cs`: two players
    step on the levers, the door opens, both reach the exit, level complete; trace each message that goes through the
    mediator. Do not register it (I1 does).
  - Tests: lever change opens the door only through the mediator, Latch vs Hold, exit completion needs both players,
    a restarted level (prototype clone) still works, colleagues hold no reference to each other. Existing
    `GameRulesTests` and gameplay integration tests stay green.

- [x] **M2** (sonnet) `docs/patterns/Mediator.md` (same shape as the other docs): before (levers/door/exit logic
  scattered, or colleagues talking directly) and after diagrams, a sequence diagram of one tick, and **Mediator vs
  Observer** (Observer broadcasts to subscribers who don't know each other, one-way, see `Events/`; Mediator
  coordinates two-way between known colleagues and holds the rule that ties them together).

## Integration (main checkout, after all lanes merged)

- [x] **I1** (sonnet) Register and wire the three patterns.
  - `PatternCatalog.Infos`: entries for composite, flyweight, mediator (owner "P2 (Composite, Flyweight, Mediator)",
    problem, course rule, how met), in the style of the existing P2 entries.
  - `PatternDemoCatalog.All`: add the three demos.
  - `PatternsController`: actions `composite/demo` (`mode`), `flyweight/demo` (`width`, `height`), `mediator/demo`;
    and the missing `chain-of-responsibility/demo` action (pre-existing 404, Lukas's demo exists).
  - Regenerate `docs/openapi.json`; update the table in `docs/patterns/README.md` and the pattern column in
    `docs/ARCHITECTURE.md`.
  - Done check: full suite green with zero failures, including all `EveryDemo_HasAWorkingEndpoint` cases.

## Review

- [x] **R1** (default model) Fresh-eyes defence review of everything Rapolas's lanes added (`git diff main...HEAD`,
  excluding the bin/obj removal). For each pattern: can a student explain every class in a minute? Remove redundant
  comments, needless indirection, dead code; check the shared style rules; check each course rule is visibly met and
  each doc matches the code. Fix what you find, keep tests green, then update `docs/STATE.md` (focus, next steps:
  Rapolas reviews and asks to merge) and report the open questions for Rapolas.

## Notes and defaults (workers append here)

- C1: transparency kept as planned (`ITransparentMapArea` + `TransparentTileArea : TileArea`); `MapRegion` implements
  the transparent interface, so no region logic is duplicated and the leaf only adds the throwing methods.
- C1: `CompositeDemo` reads `mode` as a plain string (`Transparent`, anything else = `Safe`), no extra enum type
  (default, confirm in the morning). I1: the controller action can take `string? mode`.
- C1: the Exit region is read from the grid (Door + Exit terrain), not from `LevelState.Door`/`ExitTiles`; the preview
  tree goes down to single tiles (leaves have empty `Children`) (default, confirm in the morning).
- F1: `TerrainKind` moved out of `Tile.cs` into its own `TerrainKind.cs` (one type per file); same namespace, no
  caller changes. `Grid` marked `[DesignPattern("Flyweight", "Client")]`, `Tile` "Flyweight", `TileFactory`
  "FlyweightFactory". `FlyweightDemo` fills two plain `Tile[,]` arrays (naive vs factory) over a fixed pattern (walls
  round the edge, water/pit by `(7x + 3y) % 11`) with one Dungeon wall/water/pit obstacle; width/height clamped to
  3..1000 (default, confirm in the morning). Evidence keys: `naive|flyweight` + `DistinctTiles|AllocatedBytes|ElapsedMs`.
- M1: the mediator is created in `GameWorld.Replace` (called by BeginLevel, restart, Resume and memento Restore), not
  only in `BeginLevel`, so every level object the world switches to gets its own mediator. Cloned levers copy the old
  mediator reference (`MemberwiseClone`); the new mediator's constructor re-registers itself, so it is overwritten.
- M1: `ExitZone` is runtime state made per level from `level.ExitTiles` in `GameWorld.Replace`, not stored in
  `LevelState`, so the Prototype clone stays unchanged and the Memento keeps using `Capture/RestorePlayersOnExit`
  (now on `ExitMediator`, delegating to the zone). (default, confirm in the morning)
- M1: `ExitDoor` is a passive colleague: the mediator calls `Open()`/`Close()`; the door reports nothing, so it holds
  no mediator field. Levers and the exit zone hold only `IExitMediator`. (default, confirm in the morning)
- M1: interface is `LeverChanged(Lever, PlayerEntity?)` and `ExitOccupancyChanged(ExitZone, PlayerEntity)` (the player
  is needed for the event text). The door reacts inside `LeverChanged`, so on a tick where a player also dies the
  `DoorOpened` event can now come before `GameLost`; no test depends on that order.
- M1: `GameSession.TickPlaying` calls `Exit.UpdateLevers(players)` and `Exit.UpdateExit(players)`; events go to
  `GameWorld.Events`, passed to the mediator's constructor.
- M1: `Lever.IsActive` and `ExitDoor.IsOpen` setters are now private, so the Prototype demo/test mark the played clone
  with `clone.Door!.Open()` instead of `Levers[0].IsActive = true` (Prototype.md sample output updated).
- M1: renamed `ExitMechanism` references in USE_CASE_MAPPING, CODE_WALKTHROUGH, Observer.md, Command.md. Left for I1:
  `docs/ARCHITECTURE.md` lines 30 and 108 still say `ExitMechanism` (reserved file). P2_ROADMAP/IMPLEMENTATION_PLAN
  are historical and left as is.
- I1: `ApiDocumentation.cs` needs an entry per controller action, so the four new actions got one each (not in the
  reserved list, required by the OpenAPI tests). `docs/patterns/README.md` got a Rapolas (P2) row; the "all 12" demo
  count line there is left as is.
- R1: fixes: `CompositeTests` to a block-scoped namespace; `CompositeDemo` reads the door from the level instead of a
  hard-coded (11, 12); `ExitZone` sets its set in the constructor; `MediatorDemo.Map` private, `Key` braces;
  Composite.md no longer claims `LevelPreviewer.ToDto` could drop its type check in the transparent variant
  (`Children` is typed `IMapArea`). Docs otherwise match the code.
