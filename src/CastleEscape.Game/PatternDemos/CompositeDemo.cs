using CastleEscape.Contracts.Patterns;
using CastleEscape.Game.World;
using CastleEscape.Game.World.Regions;

namespace CastleEscape.Game.PatternDemos
{
    /// <summary>
    /// Builds the tutorial level's region tree, prints it, then tries to add a child to a single tile with the safe
    /// (<c>mode=Safe</c>) or the transparent (<c>mode=Transparent</c>) variant.
    /// </summary>
    public sealed class CompositeDemo : IPatternDemo
    {
        public string Key
        {
            get
            {
                return "composite";
            }
        }

        public PatternDemoResponse Run(DemoOptions options)
        {
            var transparent = string.Equals(options.Get("mode", "Safe"), "Transparent", StringComparison.OrdinalIgnoreCase);
            var trace = new DemoTrace("Composite");

            var level = DemoWorld.TutorialLevel();
            var root = LevelRegions.Build(level);
            trace.Line("Region tree of the tutorial level (root.TileCount() asks every child, which asks its children):");
            PrintTree(trace, root, "  ");

            var tilePos = new GridPos(1, 1);
            var otherTile = new TileArea(new GridPos(2, 1));
            string outcome;
            if (transparent)
            {
                trace.Line("Transparent: the client holds an ITransparentMapArea and calls Add without checking what it is.");
                ITransparentMapArea area = new TransparentTileArea(tilePos);
                try
                {
                    area.Add(otherTile);
                    outcome = "Add succeeded";
                }
                catch (InvalidOperationException ex)
                {
                    outcome = "the call compiled, then threw InvalidOperationException: " + ex.Message;
                }
            }
            else
            {
                trace.Line("Safe: IMapArea has no Add, so the client must check for a MapRegion first.");
                IMapArea area = new TileArea(tilePos);
                if (area is MapRegion region)
                {
                    region.Add(otherTile);
                    outcome = "added to " + region.Name;
                }
                else
                {
                    outcome = area.Name + " is not a MapRegion, so the client skips Add (the compiler would reject it).";
                }
            }
            trace.Line("  Result: " + outcome);

            trace.Evidence("mode", transparent ? "Transparent" : "Safe")
                .Evidence("totalTiles", root.TileCount())
                .Evidence("containsDoor", root.Contains(level.Door!.Tile))
                .Evidence("addToTile", outcome)
                .Evidence("switch", "?mode=Safe | Transparent on this demo");
            return trace.Done("A tile and a region answer TileCount() and Contains() the same way, so the client treats "
                              + "the whole level like a single tile. Safe: only MapRegion has Add/Remove. Transparent: "
                              + "every area has them and a tile throws.");
        }

        private static void PrintTree(DemoTrace trace, IMapArea area, string indent)
        {
            trace.Line(indent + area.Name + " (" + area.TileCount() + " tiles)");
            if (area is MapRegion region)
            {
                foreach (var child in region.Children)
                {
                    PrintTree(trace, child, indent + "  ");
                }
            }
        }
    }
}
