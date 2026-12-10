using System.Diagnostics;
using CastleEscape.Contracts;
using CastleEscape.Contracts.Patterns;
using CastleEscape.Game.Content;
using CastleEscape.Game.Generation.Themes;
using CastleEscape.Game.World;

namespace CastleEscape.Game.PatternDemos
{
    /// <summary>
    /// Fills the same large layout twice, once with a new <see cref="Tile"/> per cell and once through a
    /// <see cref="TileFactory"/>, and measures tile objects, allocated bytes and time for each.
    /// </summary>
    public sealed class FlyweightDemo : IPatternDemo
    {
        public string Key
        {
            get
            {
                return "flyweight";
            }
        }

        public PatternDemoResponse Run(DemoOptions options)
        {
            var width = Math.Clamp(options.GetInt("width", 200), 3, 1000);
            var height = Math.Clamp(options.GetInt("height", 200), 3, 1000);
            var theme = ThemeFactories.For(LevelTheme.Dungeon, DemoWorld.Catalog);
            var obstacles = new Dictionary<TerrainKind, Obstacle>
            {
                [TerrainKind.Wall] = theme.CreateWall(),
                [TerrainKind.Water] = theme.CreateWater(),
                [TerrainKind.Pit] = theme.CreatePit(),
            };
            var trace = new DemoTrace("Flyweight");
            trace.Line($"Same layout twice: {width}x{height} = {width * height} cells (walls round the edge, water and pits inside).");

            // Warm up both fills so JIT compilation is not measured. Allocations are this thread's, not retained RAM.
            FillNaive(width, height, obstacles);
            FillShared(width, height, obstacles, new TileFactory());

            var naiveBytesBefore = GC.GetAllocatedBytesForCurrentThread();
            var naiveStart = Stopwatch.GetTimestamp();
            var naive = FillNaive(width, height, obstacles);
            var naiveMs = Stopwatch.GetElapsedTime(naiveStart).TotalMilliseconds;
            var naiveBytes = GC.GetAllocatedBytesForCurrentThread() - naiveBytesBefore;
            var naiveDistinct = DistinctTiles(naive);

            var sharedBytesBefore = GC.GetAllocatedBytesForCurrentThread();
            var sharedStart = Stopwatch.GetTimestamp();
            var factory = new TileFactory();
            var shared = FillShared(width, height, obstacles, factory);
            var sharedMs = Stopwatch.GetElapsedTime(sharedStart).TotalMilliseconds;
            var sharedBytes = GC.GetAllocatedBytesForCurrentThread() - sharedBytesBefore;
            var sharedDistinct = DistinctTiles(shared);

            trace.Line($"Naive (new Tile per cell): {naiveDistinct} tile objects, {naiveBytes} bytes allocated, {naiveMs:F3} ms");
            trace.Line($"Flyweight (TileFactory):   {sharedDistinct} tile objects, {sharedBytes} bytes allocated, {sharedMs:F3} ms");
            trace.Line($"Both include the {width}x{height} reference array; the difference is the tile objects themselves.");

            return trace
                .Evidence("width", width)
                .Evidence("height", height)
                .Evidence("naiveDistinctTiles", naiveDistinct)
                .Evidence("naiveAllocatedBytes", naiveBytes)
                .Evidence("naiveElapsedMs", naiveMs)
                .Evidence("flyweightDistinctTiles", sharedDistinct)
                .Evidence("flyweightAllocatedBytes", sharedBytes)
                .Evidence("flyweightElapsedMs", sharedMs)
                .Done("Each cell stores only a reference; the factory shares one immutable tile per terrain and obstacle, "
                      + "so tile objects drop from one per cell to one per kind.");
        }

        private static Tile[,] FillNaive(int width, int height, Dictionary<TerrainKind, Obstacle> obstacles)
        {
            var tiles = new Tile[width, height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var terrain = TerrainAt(x, y, width, height);
                    tiles[x, y] = new Tile(terrain, obstacles.GetValueOrDefault(terrain));
                }
            }
            return tiles;
        }

        private static Tile[,] FillShared(int width, int height, Dictionary<TerrainKind, Obstacle> obstacles, TileFactory factory)
        {
            var tiles = new Tile[width, height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var terrain = TerrainAt(x, y, width, height);
                    tiles[x, y] = factory.Get(terrain, obstacles.GetValueOrDefault(terrain));
                }
            }
            return tiles;
        }

        private static TerrainKind TerrainAt(int x, int y, int width, int height)
        {
            if (x == 0 || y == 0 || x == width - 1 || y == height - 1)
            {
                return TerrainKind.Wall;
            }

            var pattern = (x * 7 + y * 3) % 11;
            if (pattern == 0)
            {
                return TerrainKind.Water;
            }
            if (pattern == 1)
            {
                return TerrainKind.Pit;
            }
            return TerrainKind.Floor;
        }

        private static int DistinctTiles(Tile[,] tiles)
        {
            var distinct = new HashSet<Tile>(ReferenceEqualityComparer.Instance);
            foreach (var tile in tiles)
            {
                distinct.Add(tile);
            }
            return distinct.Count;
        }
    }
}
