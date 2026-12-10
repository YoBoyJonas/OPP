# Composite — level map regions

**Owner:** Rapolas · **Category:** Structural · **Code:** `src/CastleEscape.Game/World/Regions/` (`IMapArea`, `TileArea`, `MapRegion`, `ITransparentMapArea`, `TransparentTileArea`, `LevelRegions`)
**Demo:** `CompositeDemo` (`Key => "composite"`, option `mode=Safe|Transparent`). Registered with the other P2 demos.
**Used by:** `LevelPreviewer` (the `regions` tree in `GET /api/levels/{index}/preview`).

## Problem in this game

A level is a flat grid of tiles. Designers and the level preview want to ask questions about parts of the map:
how many water tiles are there, which pits form one patch, is this position inside the exit area. Water and pits
come in separate patches, and "the exit" is the door tile plus the exit tiles. Without a structure, every caller
loops over the grid and repeats its own flood fill and counting, and a single tile and a whole group are
handled by different code.

## Why Composite

The map is a tree: the level holds regions, a region holds patches, a patch holds tiles. A client wants to ask
"how many tiles?" and "does this contain that position?" in the same way at every level of the tree. Composite gives a
tile and a group the same interface (`IMapArea`), so `root.TileCount()` just works: a region adds up its children,
a tile answers 1.

## Participants

| Role | Class |
|---|---|
| Component | `IMapArea` (`Name`, `TileCount()`, `Contains(pos)`) |
| Leaf | `TileArea` (one tile) |
| Composite | `MapRegion` (a named list of child areas: `Add`, `Remove`, `Children`) |
| Client | `LevelRegions.Build(level)` builds the tree from the grid; `LevelPreviewer` reads it |
| Transparent variant | `ITransparentMapArea`, `TransparentTileArea` |

The tree built for a level:

```text
Level
  Water      Water 1 (tiles) ... Water n
  Pits       Pits 1 ... Pits n          (one sub-region per connected patch)
  Exit       the door tile and the exit tiles
```

## Before and after

Before: no structure over the map. Every client walks the grid itself and handles a single tile and a group of
tiles with different code.

```mermaid
classDiagram
    class Grid {
        +Width int
        +Height int
        +GetTile(pos) Tile
    }
    class Tile {
        +Terrain TerrainKind
        +Obstacle Obstacle
    }
    class LevelPreviewer {
        <<Client>>
        +Preview(index, seed, preset) LevelPreviewResponse
    }
    Grid "1" --> "w x h" Tile
    LevelPreviewer ..> Grid : loops over every cell, counts and groups by hand
```

After: a tile and a region answer the same `IMapArea` interface.

```mermaid
classDiagram
    class IMapArea {
        <<interface, Component>>
        +Name string
        +TileCount() int
        +Contains(pos GridPos) bool
    }
    class TileArea {
        <<Leaf>>
        +Position GridPos
    }
    class MapRegion {
        <<Composite>>
        -_children List~IMapArea~
        +Children
        +Add(area)
        +Remove(area) bool
    }
    class ITransparentMapArea {
        <<interface, transparent variant>>
        +Children
        +Add(area)
        +Remove(area) bool
    }
    class TransparentTileArea {
        <<Leaf, transparent variant>>
        +Add(area) throws
        +Remove(area) throws
    }
    class LevelRegions {
        <<Client>>
        +Build(level) MapRegion
    }
    IMapArea <|.. TileArea
    IMapArea <|.. MapRegion
    IMapArea <|-- ITransparentMapArea
    ITransparentMapArea <|.. MapRegion
    ITransparentMapArea <|.. TransparentTileArea
    TileArea <|-- TransparentTileArea
    MapRegion o-- IMapArea : children
    LevelRegions ..> MapRegion : builds
```

## Key code

```csharp
public int TileCount()                         // MapRegion: ask every child, whatever it is
{
    var total = 0;
    foreach (var child in _children)
    {
        total += child.TileCount();
    }
    return total;
}

public int TileCount()                         // TileArea: a single tile
{
    return 1;
}
```

`Contains` works the same way: a region is true if any child contains the position, a tile if the position is its own.
`LevelRegions.Build` reads only the grid (terrain and `Grid.Neighbours`), so it works for the procedural and the
preset level builders without changing either. Real use: the preview endpoint returns the tree
(`PreviewRegionDto(Name, TileCount, Children)`), so the level editor can show "Water 2: 7 tiles".

## Requirement: "switch between transparency and safety at the defence; explain how it differs from Decorator"

The game uses the **safe** variant. `Add`, `Remove` and `Children` exist only on `MapRegion`. A client holding an
`IMapArea` cannot even write `area.Add(x)`: it must check `area is MapRegion` first, so adding a child to a tile is
impossible by construction. The price is that clients must type-check to walk the tree (see `PrintTree` in the demo).

The **transparent** variant declares the child methods on every area (`ITransparentMapArea`). A client never checks
types, but `TransparentTileArea.Add` can only throw `InvalidOperationException` at run time.

| | Safe (default) | Transparent |
|---|---|---|
| Child methods on | `MapRegion` only | every area |
| Client must check the type | yes (`is MapRegion`) | no |
| Adding to a tile | does not compile | compiles, throws at run time |
| Uniformity of the interface | lower | full (the textbook "transparent") |

`CompositeDemo` shows both with `?mode=Safe` and `?mode=Transparent`.

**Switching the game itself, the exact change:** in `LevelRegions.cs` replace the two `new TileArea(pos)` calls (in
`FillPatch` and `Exit`) with `new TransparentTileArea(pos)`. `MapRegion` already implements `ITransparentMapArea`, so
nothing else changes. Clients that want transparent behaviour then hold `ITransparentMapArea` instead of `IMapArea`.
`Children` stays typed `IMapArea`, so a client that walks the whole tree (like `LevelPreviewer.ToDto`) still casts
each child; to drop that cast too, `Children` would have to return `ITransparentMapArea`.

## Composite vs Decorator

Both wrap a common interface, and both can be nested. They answer different questions.

| | Composite | Decorator |
|---|---|---|
| Wraps | **many** children | **exactly one** object |
| Purpose | treat a whole like a part (sum, search over a tree) | add behaviour to one object |
| Result of a call | combines the children's results (`TileCount()` is a sum) | the inner result, changed (speed times 1.5) |
| Structure | a tree | a chain |
| Live example | `MapRegion` holds many `IMapArea`s | `SprintDecorator(IAbilities inner)` in `src/CastleEscape.Game/Powers/Abilities.cs` |

In the game: `MapRegion.TileCount()` adds up all its children, while `SprintDecorator` wraps a single `IAbilities`,
multiplies its speed and passes everything else through. A region never changes what a tile does; it only groups tiles.

## Likely live-change requests

| Request | Where to edit |
|---|---|
| "Switch to the transparent variant" | `LevelRegions.cs`: `new TileArea(pos)` becomes `new TransparentTileArea(pos)` (two places); or `?mode=Transparent` on the demo. |
| "Add a region, e.g. Walls or Spawn area" | A new method in `LevelRegions` like `Exit`, then `root.Add(...)` in `Build`. |
| "Add an operation, e.g. list every position" | Add the method to `IMapArea`, implement it in `TileArea` (return itself) and `MapRegion` (concatenate children). |
| "Remove a tile from a region" | `region.Remove(area)` (safe: check `is MapRegion` first). |
| "Why does a region not hold a parent reference?" | Nothing needs to walk upwards; add `Parent` to `IMapArea` if a feature does. |
