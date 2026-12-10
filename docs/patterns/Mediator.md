# Mediator — levers, exit door and exit zone

**Owner:** Rapolas · **Category:** Behavioral · **Code:** `src/CastleEscape.Game/World/` (`IExitMediator.cs`, `ExitMediator.cs`, `Lever.cs`, `ExitDoor.cs`, `ExitZone.cs`)
**Demo:** `MediatorDemo` in `src/CastleEscape.Game/PatternDemos/` (registered with the other P2 demos in the integration step)
**Used by:** `GameWorld` makes one `ExitMediator` per level; `GameSession.TickPlaying` calls `UpdateLevers` and `UpdateExit` on it.

## Problem in this game

To leave a level, three different things must work together (rules DOOR-1, DOOR-2, D1, D2):
- every lever must be held down by a player, then the door opens;
- in `Latch` mode the door stays open, in `Hold` mode it closes again when a lever is released;
- the level is complete only when both players stand still on exit tiles at the same time.

Without a mediator the lever would have to know the door and the other levers, and the door would have to know the
exit tiles. Every new rule or new object would touch all of them.

## Why Mediator

Mediator moves the rule that ties the objects together into one class. The objects (colleagues) only report what
happened to them and only know the `IExitMediator` interface. `ExitMediator` decides what follows: open or close the
door, add the event, check whether both players are on the exit. It mediates between three different classes:
`Lever`, `ExitDoor` and `ExitZone`.

## Participants

| Role | Class |
|---|---|
| Mediator | `IExitMediator` (`LeverChanged`, `ExitOccupancyChanged`) |
| ConcreteMediator | `ExitMediator` (owns DOOR-1, DOOR-2, D1, D2, and the exit events) |
| Colleague 1 | `Lever`: active while a player stands on it; reports each change |
| Colleague 2 | `ExitZone`: exit tiles and the players standing on them; reports arrivals and departures |
| Colleague 3 | `ExitDoor`: `Open()` / `Close()`; passive, told by the mediator, reports nothing |

## Before and after

Before: colleagues talk to each other, and the logic is spread over all of them.

```mermaid
classDiagram
    class Lever
    class ExitDoor
    class ExitZone
    Lever --> ExitDoor : opens it
    Lever --> Lever : checks the other levers
    ExitDoor --> ExitZone : who may pass?
    note for Lever "each class carries part of\nDOOR-1, D1, DOOR-2"
```

After: colleagues know only the mediator, which holds the rules.

```mermaid
classDiagram
    class IExitMediator {
        <<interface, Mediator>>
        +LeverChanged(lever, player)
        +ExitOccupancyChanged(zone, player)
    }
    class ExitMediator {
        <<ConcreteMediator>>
        +UpdateLevers(players)
        +UpdateExit(players) bool
    }
    class Lever {
        +IsActive bool
        +CheckPlayers(players)
    }
    class ExitZone {
        +Holds(playerId) bool
        +CheckPlayers(players)
    }
    class ExitDoor {
        +IsOpen bool
        +Open()
        +Close()
    }
    IExitMediator <|.. ExitMediator
    Lever --> IExitMediator : reports to
    ExitZone --> IExitMediator : reports to
    ExitMediator --> Lever : asks to check players
    ExitMediator --> ExitZone : asks to check players
    ExitMediator --> ExitDoor : Open / Close
```

## How it works (sequence)

One tick where the second player steps on the last lever:

```mermaid
sequenceDiagram
    participant S as GameSession
    participant M as ExitMediator
    participant L as Lever
    participant D as ExitDoor
    participant Z as ExitZone

    S->>M: UpdateLevers(players)
    M->>L: CheckPlayers(players)
    L->>L: IsActive = true
    L->>M: LeverChanged(lever, player)
    M->>M: events += LeverChanged
    M->>M: all levers active?
    M->>D: Open()
    M->>M: events += DoorOpened
    S->>M: UpdateExit(players)
    M->>Z: CheckPlayers(players)
    Z-->>M: ExitOccupancyChanged(zone, player) when someone arrives
    M->>Z: Holds(player) for both players
    M-->>S: true when both are on the exit
```

## Key code

```csharp
// A colleague only reports. It does not know the door, the other levers or the exit zone.
IsActive = active;
if (_mediator != null)
{
    _mediator.LeverChanged(this, standing);
}
```

```csharp
// The mediator holds the rule: all levers active opens the door; Latch keeps it open.
var shouldBeOpen = AllLeversActive();
if (_doorMode == DoorMode.Latch && _door.IsOpen)
{
    shouldBeOpen = true;
}
```

```csharp
// The mediator registers itself with its colleagues when it is made.
foreach (var lever in levers)
{
    lever.SetMediator(this);
}
exitZone.SetMediator(this);
```

`GameWorld.Replace` makes a new `ExitMediator` every time the world switches to a level object (start, restart,
resume, memento restore). A cloned level (Prototype) copies the levers, so the new mediator re-registers itself with
the clones and a restarted level never reports to the old one. The Memento code saves and restores the players on the
exit through `ExitMediator`, which delegates to `ExitZone`.

## Requirement: mediates between at least 3 different classes

`Lever`, `ExitDoor` and `ExitZone` are three different classes and none of them references another. The tests check
this (`MediatorTests`: colleagues hold no reference to each other, the door opens only through the mediator, Latch vs
Hold, exit needs both players, a cloned level still works). The demo has two players step on the levers, reach the
exit, and prints each message that goes through the mediator.

## Mediator vs Observer

| | Observer (`Events/`) | Mediator (`ExitMediator`) |
|---|---|---|
| Direction | One way: the subject broadcasts, observers receive | Two ways: colleagues report in, the mediator tells them what to do |
| Who knows whom | Observers do not know each other; the subject knows only the interface | Colleagues know only the mediator; the mediator knows every colleague |
| Logic | None in the subject: it just forwards events | The coordinating rule (DOOR-1, D1, DOOR-2) lives in the mediator |
| Purpose | Let any number of parties react to a fact | Remove direct links between a fixed group of objects that must cooperate |

In this game the two work together: `ExitMediator` adds `LeverChanged`, `DoorOpened` and `PlayerReachedExit` to the
event list, and the Observer publisher later sends them to the clients.

## Likely live-change requests

| Request | Where to edit |
|---|---|
| "Door needs only one lever" | `AllLeversActive` in `ExitMediator`. |
| "Add a pressure plate that also opens the door" | A new colleague class that calls the mediator; `ExitMediator` decides how it counts in `UpdateDoor`. No change to `Lever` or `ExitDoor`. |
| "A lever that closes the door again" | A branch in `UpdateDoor`; colleagues stay the same. |
| "Only one player needs to reach the exit" | The check in `UpdateExit`. |
| "Mediator vs Observer?" | See the table above. |
