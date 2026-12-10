using CastleEscape.Game.Content;
using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World;

/// <summary>
/// The level's tiles. All tile access goes through these methods; the array never leaves this class.
/// Each cell points at a shared <see cref="Tile"/> from the grid's <see cref="TileFactory"/>, so the cell is the
/// tile's position (extrinsic state). The factory lives per grid, not in a static cache: every level makes new
/// obstacle objects, so a global cache would keep growing for the server's lifetime.
/// </summary>
[DesignPattern("Flyweight", "Client")]
public class Grid
{
    private readonly Tile[,] _tiles;
    private readonly TileFactory _tileFactory;

    public Grid(int width, int height)
    {
        if (width < 1 || height < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Grid must be at least 1x1.");
        }

        Width = width;
        Height = height;
        _tiles = new Tile[width, height];
        _tileFactory = new TileFactory();
        var floor = _tileFactory.Get(TerrainKind.Floor, null);
        foreach (var pos in Positions())
        {
            _tiles[pos.X, pos.Y] = floor;
        }
    }

    /// <summary>A copy with its own tile array. Tiles are immutable, so both grids share them and the factory.</summary>
    private Grid(Grid source)
    {
        Width = source.Width;
        Height = source.Height;
        _tiles = (Tile[,])source._tiles.Clone();
        _tileFactory = source._tileFactory;
    }

    public Grid Copy() => new(this);

    public int Width { get; }
    public int Height { get; }

    public bool InBounds(GridPos pos) => pos.X >= 0 && pos.Y >= 0 && pos.X < Width && pos.Y < Height;

    /// <summary>The tile at a position; outside the grid everything is wall.</summary>
    public Tile GetTile(GridPos pos) => InBounds(pos) ? _tiles[pos.X, pos.Y] : OutOfBounds;

    public TerrainKind GetTerrain(GridPos pos) => GetTile(pos).Terrain;

    public void SetTile(GridPos pos, TerrainKind terrain, Obstacle? obstacle = null)
    {
        if (!InBounds(pos))
        {
            throw new ArgumentOutOfRangeException(nameof(pos), $"{pos} is outside the {Width}x{Height} grid.");
        }
        _tiles[pos.X, pos.Y] = _tileFactory.Get(terrain, obstacle);
    }

    /// <summary>Every position, row by row (y outer, x inner).</summary>
    public IEnumerable<GridPos> Positions()
    {
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                yield return new GridPos(x, y);
            }
        }
    }

    /// <summary>The in-bounds neighbours of a tile, in <see cref="DirectionExtensions.Cardinal"/> order.</summary>
    public IEnumerable<GridPos> Neighbours(GridPos pos) =>
        DirectionExtensions.Cardinal.Select(pos.Step).Where(InBounds);

    private static readonly Tile OutOfBounds = new(TerrainKind.Wall);
}
