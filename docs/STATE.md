# State

## Current focus

Rapolas's P2 patterns (Composite, Flyweight, Mediator) are on `main`: code, demos, endpoints, tests and
`docs/patterns/{Composite,Flyweight,Mediator}.md`. What is left is defence preparation.

P2 defence: week 16 (by 2026-12-22). Retake: 2026-12-22.

## Next steps

- [ ] Optional: `ProceduralLevelBuilder.PlacePowerObstacles` makes a new water/pit obstacle per patch, so random
  levels get one shared tile per patch, not per kind; create them once per level as `PresetLevelBuilder` does.
- [ ] Optional: a playground panel that shows the map's Composite regions and the Flyweight tile count during play.
- [ ] Tell the team that Mediator was unassigned and is now done by Rapolas.

## Waiting on the user

- MagicDraw class diagrams (before and after) for Composite, Flyweight and Mediator; the Mermaid diagrams in
  `docs/patterns/` are the source to copy from.

## Decisions

- 2026-12-10: Pattern split taken from the team's class-diagram notes. Mediator had no owner; Rapolas takes it.
- 2026-12-10: Composite models map regions over the grid (roadmap plan), not a macro command (that would sit on
  teammates' Command/Interpreter code).
- 2026-12-10: Rapolas's new code follows the global C# style, not the team's primary-constructor style.
- 2026-12-10: P2 defaults settled for the defence: `ExitZone` is per-level runtime state (rebuilt in
  `GameWorld.Replace`, like the mediator); `ExitDoor` stays a receive-only colleague (it never needs to tell anyone
  anything; levers reach it only through the mediator); Composite's Exit region is read from the grid;
  `Tile`'s constructor is `internal` so other assemblies must use `TileFactory`.
- 2026-12-10: `ExitMediator` is made in `GameWorld.Replace` (begin, restart, Resume, memento Restore), so every level
  object gets its own mediator; its constructor re-registers cloned levers. Side effect: on a tick where a player also
  dies, `DoorOpened` can come before `GameLost` (no test or client depends on the order).
- 2026-12-10: Composite: the game uses the safe variant; `CompositeDemo` switches with `mode=Safe|Transparent`.
- 2026-12-10: `bin/`/`obj/` untracked (Lukas's upload had committed them; every build dirtied 91 files).
