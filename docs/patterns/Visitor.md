# Visitor — operations over the level's entities

**Category:** Behavioral · **Code:** `src/CastleEscape.Game/World/IEntityVisitor.cs`, `src/CastleEscape.Game/Sessions/*Visitor.cs`
**Demo:** `VisitorDemo` (`POST /api/patterns/visitor/demo`)
**Used by:** `SnapshotMapper.ToRows` and `ToTickState`, `LevelPreviewer`.

## Problem in this game

A level holds items, levers and zombies. Several unrelated jobs walk all of them: drawing the map, building the
network state and totalling what a level offers. Putting each job into the entity classes would mix map, protocol
and scoring code into the game objects.

## Participants

| Role | Class |
|---|---|
| Visitor | `IEntityVisitor` |
| ConcreteVisitor 1 | `MapMarkerVisitor`: legend characters on the map rows |
| ConcreteVisitor 2 | `SnapshotVisitor`: state DTOs for the tick message |
| ConcreteVisitor 3 | `LevelStatisticsVisitor`: counts, score and lives on offer |
| Element | `IVisitableEntity`: `ItemEntity`, `Lever`, `ZombieEntity` |
| ObjectStructure | `LevelState` |

## Before and after

Before: `SnapshotMapper` had one conversion method per entity type, and a new job meant another set of loops.

```mermaid
classDiagram
    class SnapshotMapper {
        -ToItemState(item)
        -ToZombieState(zombie)
    }
    SnapshotMapper --> ItemEntity
    SnapshotMapper --> Lever
    SnapshotMapper --> ZombieEntity
```

After: each job is one visitor class.

```mermaid
classDiagram
    class IEntityVisitor {
        <<interface>>
        +Visit(ItemEntity)
        +Visit(Lever)
        +Visit(ZombieEntity)
    }
    class IVisitableEntity {
        <<interface>>
        +Accept(IEntityVisitor)
    }
    IEntityVisitor <|.. MapMarkerVisitor
    IEntityVisitor <|.. SnapshotVisitor
    IEntityVisitor <|.. LevelStatisticsVisitor
    IVisitableEntity <|.. ItemEntity
    IVisitableEntity <|.. Lever
    IVisitableEntity <|.. ZombieEntity
    LevelState o-- IVisitableEntity
```

## Key code

```csharp
// Element: the entity picks the overload for its own type (double dispatch).
public void Accept(IEntityVisitor visitor)
{
    visitor.Visit(this);
}
```

```csharp
// Fog of war: only the entities in view accept the snapshot visitor.
var snapshot = new SnapshotVisitor();
foreach (var item in InView(level.Items, visible)) item.Accept(snapshot);
```

## Requirement: at least 3 visitor classes

`MapMarkerVisitor`, `SnapshotVisitor` and `LevelStatisticsVisitor`. `VisitorTests` checks each one.

## Likely live-change requests

| Request | Where to edit |
|---|---|
| "Add a fourth visitor" | A new class implementing `IEntityVisitor`; call `level.Accept` with it. |
| "Count zombie damage too" | `Visit(ZombieEntity)` in `LevelStatisticsVisitor`. |
| "Add a new entity type" | A new `Visit` overload in the interface and in every visitor. This is the cost of the pattern. |
