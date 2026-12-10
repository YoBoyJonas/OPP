using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World.Regions
{
    /// <summary>One map tile.</summary>
    [DesignPattern("Composite", "Leaf")]
    public class TileArea : IMapArea
    {
        public TileArea(GridPos position)
        {
            Position = position;
        }

        public GridPos Position { get; }

        public string Name
        {
            get
            {
                return "Tile " + Position;
            }
        }

        public int TileCount()
        {
            return 1;
        }

        public bool Contains(GridPos pos)
        {
            return pos == Position;
        }
    }
}
