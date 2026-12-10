using CastleEscape.Game.Content;
using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World
{
    /// <summary>Hands out one shared <see cref="Tile"/> per terrain and obstacle object.</summary>
    [DesignPattern("Flyweight", "FlyweightFactory")]
    public class TileFactory
    {
        private readonly Dictionary<(TerrainKind Terrain, Obstacle? Obstacle), Tile> _tiles;

        public TileFactory()
        {
            _tiles = new Dictionary<(TerrainKind Terrain, Obstacle? Obstacle), Tile>();
        }

        /// <summary>How many distinct tile objects this factory has created.</summary>
        public int Count
        {
            get
            {
                return _tiles.Count;
            }
        }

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
    }
}
