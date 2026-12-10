using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World.Regions
{
    /// <summary>A part of the level map: a single tile or a named region of other areas.</summary>
    [DesignPattern("Composite", "Component")]
    public interface IMapArea
    {
        string Name { get; }

        int TileCount();

        bool Contains(GridPos pos);
    }
}
