using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World.Regions
{
    /// <summary>A tile for the transparent variant: it has the child methods, but a tile cannot hold children.</summary>
    [DesignPattern("Composite", "Leaf (transparent)")]
    public class TransparentTileArea : TileArea, ITransparentMapArea
    {
        public TransparentTileArea(GridPos position)
            : base(position)
        {
        }

        public IReadOnlyList<IMapArea> Children
        {
            get
            {
                return Array.Empty<IMapArea>();
            }
        }

        public void Add(IMapArea area)
        {
            throw new InvalidOperationException(Name + " is a single tile and cannot hold other areas.");
        }

        public bool Remove(IMapArea area)
        {
            throw new InvalidOperationException(Name + " is a single tile and has no areas to remove.");
        }
    }
}
