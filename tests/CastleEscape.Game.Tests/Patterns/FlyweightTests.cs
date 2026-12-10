using CastleEscape.Contracts;
using CastleEscape.Game.Configuration;
using CastleEscape.Game.Content;
using CastleEscape.Game.Generation;
using CastleEscape.Game.Generation.Themes;
using CastleEscape.Game.PatternDemos;
using CastleEscape.Game.Tests.Sessions;
using CastleEscape.Game.World;

namespace CastleEscape.Game.Tests.Patterns
{
    public class FlyweightTests
    {
        private static IThemeFactory Theme
        {
            get
            {
                return ThemeFactories.For(LevelTheme.Dungeon, ContentCatalog.Instance);
            }
        }

        private static int DistinctTiles(Grid grid)
        {
            var distinct = new HashSet<Tile>(ReferenceEqualityComparer.Instance);
            foreach (var pos in grid.Positions())
            {
                distinct.Add(grid.GetTile(pos));
            }
            return distinct.Count;
        }

        [Fact]
        public void FloorGrid_HoldsOneDistinctTile()
        {
            var grid = new Grid(200, 200);

            Assert.Equal(1, DistinctTiles(grid));
        }

        [Fact]
        public void Factory_SameTerrainAndObstacle_ReturnsTheSameInstance()
        {
            var factory = new TileFactory();
            var water = Theme.CreateWater();

            var first = factory.Get(TerrainKind.Water, water);
            var second = factory.Get(TerrainKind.Water, water);

            Assert.Same(first, second);
            Assert.Equal(1, factory.Count);
        }

        [Fact]
        public void Factory_DifferentObstacle_ReturnsADifferentInstance()
        {
            var factory = new TileFactory();

            var first = factory.Get(TerrainKind.Pit, Theme.CreatePit());
            var second = factory.Get(TerrainKind.Pit, Theme.CreatePit());

            Assert.NotSame(first, second);
            Assert.Equal(2, factory.Count);
        }

        [Fact]
        public void Factory_SameObstacleOnAnotherTerrain_ReturnsADifferentInstance()
        {
            var factory = new TileFactory();

            var floor = factory.Get(TerrainKind.Floor, null);
            var door = factory.Get(TerrainKind.Door, null);

            Assert.NotSame(floor, door);
            Assert.Equal(TerrainKind.Door, door.Terrain);
        }

        [Fact]
        public void Grid_SetTile_SharesTheTileBetweenCells()
        {
            var grid = new Grid(10, 10);
            var water = Theme.CreateWater();

            grid.SetTile(new GridPos(2, 2), TerrainKind.Water, water);
            grid.SetTile(new GridPos(7, 5), TerrainKind.Water, water);

            Assert.Same(grid.GetTile(new GridPos(2, 2)), grid.GetTile(new GridPos(7, 5)));
            Assert.Same(water, grid.GetTile(new GridPos(2, 2)).Obstacle);
            Assert.Equal(2, DistinctTiles(grid));
        }

        [Fact]
        public void Copy_SharesTheTileInstances()
        {
            var grid = new Grid(10, 10);
            var pit = Theme.CreatePit();
            grid.SetTile(new GridPos(1, 1), TerrainKind.Pit, pit);

            var copy = grid.Copy();
            copy.SetTile(new GridPos(3, 3), TerrainKind.Pit, pit);

            Assert.Same(grid.GetTile(new GridPos(1, 1)), copy.GetTile(new GridPos(1, 1)));
            Assert.Same(grid.GetTile(new GridPos(1, 1)), copy.GetTile(new GridPos(3, 3)));
            Assert.Equal(TerrainKind.Floor, grid.GetTerrain(new GridPos(3, 3)));
        }

        [Fact]
        public void TutorialLevel_UsesAHandfulOfTileObjects()
        {
            var level = DemoWorld.TutorialLevel();

            Assert.InRange(DistinctTiles(level.Grid), 2, 10);
        }

        [Fact]
        public void GeneratedLevels_ShareOneTilePerTerrainKind()
        {
            var levels = new LevelProvider(TestGame.Catalog, new GameOptions(), new GenerationOptions());

            for (var index = 1; index <= 10; index++)
            {
                for (var seed = 0; seed < 10; seed++)
                {
                    var level = levels.Generate(TestGame.Catalog.GetLevel(index), seed * 101);

                    var terrains = new HashSet<TerrainKind>();
                    foreach (var pos in level.Grid.Positions())
                    {
                        terrains.Add(level.Grid.GetTerrain(pos));
                    }
                    Assert.Equal(terrains.Count, DistinctTiles(level.Grid));
                }
            }
        }

        [Fact]
        public void Demo_FlyweightRun_AllocatesLessThanTheNaiveRun()
        {
            var options = new DemoOptions(new Dictionary<string, string> { ["width"] = "100", ["height"] = "100" });

            var result = new FlyweightDemo().Run(options);

            Assert.Equal(100 * 100, result.Evidence["naiveDistinctTiles"]);
            Assert.InRange((int)result.Evidence["flyweightDistinctTiles"]!, 1, 10);
            Assert.True((long)result.Evidence["flyweightAllocatedBytes"]! < (long)result.Evidence["naiveAllocatedBytes"]!);
        }
    }
}
