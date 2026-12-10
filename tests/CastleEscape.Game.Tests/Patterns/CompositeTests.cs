using CastleEscape.Game.Configuration;
using CastleEscape.Game.Content;
using CastleEscape.Game.Generation;
using CastleEscape.Game.PatternDemos;
using CastleEscape.Game.World;
using CastleEscape.Game.World.Regions;

namespace CastleEscape.Game.Tests.Patterns
{
    public class CompositeTests
    {
        [Fact]
        public void TileCount_SumsThroughNestedRegions()
        {
            var patch = new MapRegion("Patch");
            patch.Add(new TileArea(new GridPos(1, 1)));
            patch.Add(new TileArea(new GridPos(1, 2)));
            var water = new MapRegion("Water");
            water.Add(patch);
            water.Add(new TileArea(new GridPos(5, 5)));
            var level = new MapRegion("Level");
            level.Add(water);
            level.Add(new TileArea(new GridPos(9, 9)));

            Assert.Equal(2, patch.TileCount());
            Assert.Equal(3, water.TileCount());
            Assert.Equal(4, level.TileCount());
        }

        [Fact]
        public void Contains_LooksThroughTheWholeTree()
        {
            var patch = new MapRegion("Patch");
            patch.Add(new TileArea(new GridPos(1, 1)));
            var level = new MapRegion("Level");
            level.Add(patch);

            Assert.True(level.Contains(new GridPos(1, 1)));
            Assert.False(level.Contains(new GridPos(2, 1)));
        }

        [Fact]
        public void Remove_TakesAChildOutOfTheCount()
        {
            var tile = new TileArea(new GridPos(1, 1));
            var region = new MapRegion("Patch");
            region.Add(tile);

            Assert.True(region.Remove(tile));

            Assert.Equal(0, region.TileCount());
            Assert.Empty(region.Children);
        }

        [Fact]
        public void TutorialPreset_HasOneWaterPatch_OnePitPatch_AndTheExit()
        {
            var level = DemoWorld.TutorialLevel();

            var root = LevelRegions.Build(level);

            Assert.Equal("Level", root.Name);
            var water = Child(root, "Water");
            var pits = Child(root, "Pits");
            var exit = Child(root, "Exit");
            Assert.Single(water.Children);
            Assert.Equal(6, water.TileCount());
            Assert.Single(pits.Children);
            Assert.Equal(4, pits.TileCount());
            Assert.Equal(3, exit.TileCount());
            Assert.True(exit.Contains(level.Door!.Tile));
            Assert.Equal(13, root.TileCount());
        }

        [Fact]
        public void SeparateWaterPools_BecomeSeparateSubRegions()
        {
            var grid = new Grid(6, 3);
            grid.SetTile(new GridPos(0, 0), TerrainKind.Water);
            grid.SetTile(new GridPos(1, 0), TerrainKind.Water);
            grid.SetTile(new GridPos(1, 1), TerrainKind.Water);
            grid.SetTile(new GridPos(4, 2), TerrainKind.Water);
            grid.SetTile(new GridPos(2, 2), TerrainKind.Water); // touches (1,1) only diagonally
            var level = new LevelState(ContentCatalog.Instance.GetLevel(1), 1, grid);

            var water = Child(LevelRegions.Build(level), "Water");

            Assert.Equal(3, water.Children.Count);
            Assert.Equal(3, water.Children[0].TileCount());
            Assert.Equal(1, water.Children[1].TileCount());
            Assert.Equal(1, water.Children[2].TileCount());
            Assert.Equal(5, water.TileCount());
        }

        [Fact]
        public void SafeLeaf_HasNoAddMethod_SoTheClientMustCheckForARegion()
        {
            IMapArea area = new TileArea(new GridPos(1, 1));

            Assert.False(area is MapRegion);
            Assert.Null(typeof(TileArea).GetMethod("Add"));
        }

        [Fact]
        public void TransparentLeaf_ThrowsOnAdd_AndHasNoChildren()
        {
            ITransparentMapArea tile = new TransparentTileArea(new GridPos(1, 1));

            Assert.Throws<InvalidOperationException>(() => tile.Add(new TileArea(new GridPos(2, 2))));
            Assert.Throws<InvalidOperationException>(() => tile.Remove(new TileArea(new GridPos(2, 2))));
            Assert.Empty(tile.Children);
            Assert.Equal(1, tile.TileCount());
        }

        [Fact]
        public void TransparentRegion_AcceptsChildrenThroughTheSameInterface()
        {
            ITransparentMapArea region = new MapRegion("Patch");

            region.Add(new TransparentTileArea(new GridPos(1, 1)));

            Assert.Equal(1, region.TileCount());
        }

        [Fact]
        public void Preview_ContainsTheRegionTree()
        {
            var previewer = new LevelPreviewer(ContentCatalog.Instance, new GameOptions(), new GenerationOptions());

            var preview = previewer.Preview(1, 42, "tutorial");

            Assert.Equal("Level", preview.Regions.Name);
            Assert.Equal(13, preview.Regions.TileCount);
            var names = new List<string>();
            foreach (var child in preview.Regions.Children)
            {
                names.Add(child.Name);
            }
            Assert.Equal(["Water", "Pits", "Exit"], names);
            Assert.Equal(6, preview.Regions.Children[0].Children[0].Children.Length);
        }

        [Theory]
        [InlineData("Safe", "MapRegion")]
        [InlineData("Transparent", "InvalidOperationException")]
        public void Demo_ShowsWhatEachVariantDoesWhenAddingToATile(string mode, string expectedOutcome)
        {
            var demo = new CompositeDemo();

            var result = demo.Run(new DemoOptions(new Dictionary<string, string> { ["mode"] = mode }));

            Assert.Equal("composite", demo.Key);
            Assert.Equal(13, result.Evidence["totalTiles"]);
            Assert.Contains(expectedOutcome, (string)result.Evidence["addToTile"]!);
        }

        private static MapRegion Child(MapRegion parent, string name)
        {
            foreach (var child in parent.Children)
            {
                if (child.Name == name)
                {
                    return (MapRegion)child;
                }
            }
            throw new InvalidOperationException($"No child region named {name}.");
        }
    }
}
