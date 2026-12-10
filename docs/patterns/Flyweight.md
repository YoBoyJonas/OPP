# Flyweight: shared grid tiles

**Owner:** Rapolas · **Category:** Structural · **Code:** `src/CastleEscape.Game/World/Tile.cs`, `World/TileFactory.cs`, `World/Grid.cs`
**Demo:** `FlyweightDemo` (`src/CastleEscape.Game/PatternDemos/FlyweightDemo.cs`, key `flyweight`, options `width`, `height`, default 200x200)
**Tests:** `tests/CastleEscape.Game.Tests/Patterns/FlyweightTests.cs`

## Problem in this game

A level is a grid of cells, and every cell is a floor, wall, water, pit or door. If each cell owns a `Tile` object,
a 200x200 grid holds 40,000 tile objects, although only a handful of different tiles exist. Every one of those
objects says the same thing ("this is water, with this obstacle definition") and costs an allocation and a garbage
collector reference.

## Why Flyweight

What a tile *is* does not change from cell to cell, so it can be one object used by many cells. The grid keeps a
reference per cell and the tile objects are shared.

| State | Where | Example |
|---|---|---|
| Intrinsic (shared, immutable) | inside `Tile` | `Terrain`, `Obstacle` (traversal rules, speed) |
| Extrinsic (differs per use) | outside `Tile` | the position: the cell `[x, y]` of the grid that points at the tile |

A `Tile` never stores its own position. Whoever asks (`Grid.GetTile(pos)`) already knows the position, so the tile
does not need to.

## Participants

| Role | Class |
|---|---|
| Flyweight | `Tile` (`Terrain`, `Obstacle`, read-only) |
| FlyweightFactory | `TileFactory` (`Get(terrain, obstacle)`, `Count`) |
| Client | `Grid` (owns one factory, stores `Tile[,]`) |

`FlyweightDemo` is a second client: it fills a plain array once without and once with the factory.

## Before and after

```mermaid
classDiagram
    class GridBefore["Grid (before)"] {
        -Tile[,] tiles
    }
    class TileBefore["Tile (before)"] {
        Terrain
        Obstacle
    }
    GridBefore "1" --> "w x h" TileBefore : new Tile per cell
```

```mermaid
classDiagram
    class Grid {
        -Tile[,] _tiles
        -TileFactory _tileFactory
        +GetTile(pos) Tile
        +SetTile(pos, terrain, obstacle)
        +Copy() Grid
    }
    class TileFactory {
        -Dictionary _tiles
        +Count int
        +Get(terrain, obstacle) Tile
    }
    class Tile {
        +Terrain TerrainKind
        +Obstacle Obstacle
    }
    Grid --> TileFactory : asks for tiles
    Grid "1" --> "w x h" Tile : references
    TileFactory "1" o-- "few" Tile : pool
```

## Key code

```csharp
public Tile Get(TerrainKind terrain, Obstacle? obstacle)
{
    var key = (terrain, obstacle);
    if (_tiles.TryGetValue(key, out var existing))
    {
        return existing;
    }

    var tile = new Tile(terrain, obstacle);
    _tiles.Add(key, tile);
    return tile;
}
```

The key is the terrain plus the obstacle *reference*. Two cells share a tile when they are the same terrain and use
the same obstacle object, which is what a level's theme hands out.

## Why the cache lives per grid

`Grid` creates its own `TileFactory`; there is no static cache. Obstacles are new objects for every level, so a
static dictionary keyed on them would keep every past level's obstacles and grow for as long as the server runs.
A per-grid factory is dropped with the level. `Grid.Copy()` (used by the Prototype clone on restart) hands the copy
the same factory and the same tiles; tiles are immutable, so sharing is safe, and `SetTile` on the copy replaces a
reference in the copy's array only.

## Measurement

Course rule: measure performance and memory. The demo fills the same layout twice (walls round the edge, water and
pits by `(7x + 3y) % 11`, floor elsewhere): naive (`new Tile` per cell into a `Tile[,]`) and through `TileFactory`.
Warm-up first; allocated bytes are `GC.GetAllocatedBytesForCurrentThread` (allocations, not retained RAM).

Run on an Intel Core i7 class laptop (Family 6 Model 186, about 2.4 GHz, 20 logical cores), Windows 11, .NET 10,
Release build, called from a scratch console that runs `FlyweightDemo.Run` directly. Time is the median of 3 runs.

| Grid | Variant | Distinct tile objects | Allocated bytes | Time (ms) |
|---|---|---|---|---|
| 50x50 | naive | 2,500 | 100,040 | 0.19 |
| 50x50 | flyweight | 4 | 20,736 | 0.67 |
| 200x200 | naive | 40,000 | 1,600,040 | 2.72 |
| 200x200 | flyweight | 4 | 328,240 | 5.54 |
| 500x500 | naive | 250,000 | 10,000,056 | 39.45 |
| 500x500 | flyweight | 4 | 2,000,736 | 28.20 |

Reading it honestly:

- Memory is the win: tile objects fall from one per cell to one per kind (4 here), and allocated bytes fall to about
  a fifth. What remains is the `Tile[,]` array of references (8 bytes per cell), which both variants need.
- Time is not the win. The factory does a dictionary lookup per cell, so for small grids it is slower; at 500x500
  the naive run's allocation and GC cost catches up and the timings are noisy (naive varied 30 to 97 ms). Do not
  claim a speed-up; claim fewer objects and less allocation.
- Run it again before the defence: `FlyweightTests.Demo_FlyweightRun_AllocatesLessThanTheNaiveRun` checks the memory
  claim automatically.

## How the course rule is met

- Intrinsic and extrinsic state are separated and named in code (`Tile` comment, this doc).
- A flyweight factory returns the shared instance (tests: same terrain and obstacle gives the same instance, another
  obstacle gives another).
- `Tile`'s constructor is `internal`: code outside the game assembly (server, other projects) can only get tiles
  through `TileFactory`. Inside the assembly only the factory and the demo's naive run call it.
- Performance and memory are measured with numbers above and by the demo.
- In the real game every level uses exactly one tile per terrain kind: the level builders create one wall, one water
  and one pit obstacle per level, so every cell of a kind gets the same factory key (test
  `GeneratedLevels_ShareOneTilePerTerrainKind`, all 10 levels × 10 seeds).

## Likely change requests at the defence

- "Show that the tile is really shared": `Assert.Same` in `FlyweightTests`, or the demo's distinct-object count.
- "Add a new tile kind": add a `TerrainKind`; the factory needs no change, it creates the tile on first `Get`.
- "Make a tile hold its position": that breaks the pattern, because each cell would need its own tile; keep the
  position as the grid index.
- "Why not a static factory?": see the per-grid cache above.
