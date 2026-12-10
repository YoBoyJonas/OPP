using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World.Regions
{
    /// <summary>
    /// Turns a finished level into a region tree: Level -> Water / Pits (one sub-region per connected patch) and Exit.
    /// Reads only the grid, so it works for every level builder.
    /// </summary>
    [DesignPattern("Composite", "Client")]
    public static class LevelRegions
    {
        public static MapRegion Build(LevelState level)
        {
            var root = new MapRegion("Level");
            root.Add(Patches(level.Grid, TerrainKind.Water, "Water"));
            root.Add(Patches(level.Grid, TerrainKind.Pit, "Pits"));
            root.Add(Exit(level.Grid));
            return root;
        }

        private static MapRegion Patches(Grid grid, TerrainKind terrain, string name)
        {
            var region = new MapRegion(name);
            var visited = new HashSet<GridPos>();
            foreach (var pos in grid.Positions())
            {
                if (grid.GetTerrain(pos) == terrain && !visited.Contains(pos))
                {
                    var patch = new MapRegion(name + " " + (region.Children.Count + 1));
                    FillPatch(grid, terrain, pos, visited, patch);
                    region.Add(patch);
                }
            }
            return region;
        }

        private static void FillPatch(Grid grid, TerrainKind terrain, GridPos start, HashSet<GridPos> visited, MapRegion patch)
        {
            var queue = new Queue<GridPos>();
            queue.Enqueue(start);
            visited.Add(start);
            while (queue.Count > 0)
            {
                var pos = queue.Dequeue();
                patch.Add(new TileArea(pos));
                foreach (var next in grid.Neighbours(pos))
                {
                    if (grid.GetTerrain(next) == terrain && !visited.Contains(next))
                    {
                        visited.Add(next);
                        queue.Enqueue(next);
                    }
                }
            }
        }

        private static MapRegion Exit(Grid grid)
        {
            var exit = new MapRegion("Exit");
            foreach (var pos in grid.Positions())
            {
                var terrain = grid.GetTerrain(pos);
                if (terrain == TerrainKind.Door || terrain == TerrainKind.Exit)
                {
                    exit.Add(new TileArea(pos));
                }
            }
            return exit;
        }
    }
}
