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
- Confirm the "(default, confirm in the morning)" notes in the task file, in particular: Mediator's `ExitZone` is
  made per level in `GameWorld.Replace` (not stored in `LevelState`); `ExitDoor` is a passive colleague; Composite's
  Exit region is read from the grid; `Tile` keeps a public constructor (the Flyweight demo's naive run needs it).

## Decisions

- 2026-12-10: Pattern split taken from the team's class-diagram notes. Mediator had no owner; Rapolas takes it.
- 2026-12-10: Composite models map regions over the grid (roadmap plan), not a macro command (that would sit on
  teammates' Command/Interpreter code).
- 2026-12-10: Rapolas's new code follows the global C# style, not the team's primary-constructor style.
- 2026-12-10: `bin/`/`obj/` untracked (Lukas's upload had committed them; every build dirtied 91 files).
