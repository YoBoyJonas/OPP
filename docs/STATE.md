# State

## Current focus

Rapolas's P2 patterns: Composite, Flyweight, Mediator. Plan and run instructions:
[tasks/p2-composite-flyweight-mediator.md](tasks/p2-composite-flyweight-mediator.md). Work happens on branch
`task/p2-composite-flyweight-mediator`; it is merged into `main` only when Rapolas says so.

P2 defence: week 16 (by 2026-12-22). Retake: 2026-12-22.

## Next steps

- [ ] Rapolas reviews the branch (all steps done, defence review R1 done, full suite green), then asks to merge
  into `main` and push. Open questions are under "Waiting on the user".
- [ ] Tell the team that Mediator was unassigned and is now done by Rapolas.

## Waiting on the user

- Review of the finished branch before it goes to `main`.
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
- 2026-12-10: `bin/`/`obj/` untracked (Lukas's upload had committed them; every build dirtied 91 files).
