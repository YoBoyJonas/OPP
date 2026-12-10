# State

## Current focus

Rapolas's P2 patterns: Composite, Flyweight, Mediator. Plan and run instructions:
[tasks/p2-composite-flyweight-mediator.md](tasks/p2-composite-flyweight-mediator.md). Work happens on branch
`task/p2-composite-flyweight-mediator`; it is merged into `main` only when Rapolas says so.

P2 defence: week 16 (by 2026-12-22). Retake: 2026-12-22.

## Next steps

- [ ] Run the task file (workflow `.claude/workflows/p2-composite-flyweight-mediator.js`).
- [ ] Rapolas reviews the branch, then asks to merge into `main` and push.
- [ ] Tell the team that Mediator was unassigned and is now done by Rapolas.

## Waiting on the user

- Review of the finished branch before it goes to `main`.

## Decisions

- 2026-12-10: Pattern split taken from the team's class-diagram notes. Mediator had no owner; Rapolas takes it.
- 2026-12-10: Composite models map regions over the grid (roadmap plan), not a macro command (that would sit on
  teammates' Command/Interpreter code).
- 2026-12-10: Rapolas's new code follows the global C# style, not the team's primary-constructor style.
- 2026-12-10: `bin/`/`obj/` untracked (Lukas's upload had committed them; every build dirtied 91 files).
