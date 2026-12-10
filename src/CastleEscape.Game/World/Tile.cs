using CastleEscape.Game.Content;
using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World
{
    /// <summary>
    /// What a grid cell is made of. Holds only intrinsic state, so one immutable instance is shared by every cell
    /// with the same terrain and obstacle; the position is extrinsic: it is the grid cell that points at the tile.
    /// The constructor is internal: code outside the game assembly gets tiles only through <see cref="TileFactory"/>.
    /// </summary>
    [DesignPattern("Flyweight", "Flyweight")]
    public class Tile
    {
        internal Tile(TerrainKind terrain, Obstacle? obstacle = null)
        {
            Terrain = terrain;
            Obstacle = obstacle;
        }

        public TerrainKind Terrain { get; }

        /// <summary>The obstacle definition for Wall, Water and Pit tiles (traversal rules, speed).</summary>
        public Obstacle? Obstacle { get; }
    }
}
