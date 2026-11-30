using System.Runtime.CompilerServices;

namespace CastleEscape;

public enum CloneMode
{
    Deep, Shallow
}

// anything that stands on a tile and belongs to the level
public abstract class Entity
{
    public GridPos Position { get; set; }

    public Entity Clone() => (Entity)MemberwiseClone();
}

public class Lever : Entity
{
    public bool IsActive { get; set; } // true while a player stands on it
}

public class GameWorld
{
    public Level Level { get; }
    public Obstacle[,] Map { get; private set; } // null = floor
    public List<Zombie> Zombies { get; private set; } = new();
    public List<ItemEntity> Items { get; private set; } = new();
    public List<Lever> Levers { get; private set; } = new();
    public List<GridPos> ExitTiles { get; } = new();
    public List<GridPos> StartTiles { get; } = new();
    public List<Player> Players { get; set; } = new();
    public GridPos Door { get; set; }
    public bool DoorOpen { get; set; }

    public int Width => Map.GetLength(0);
    public int Height => Map.GetLength(1);

    public GameWorld(Level level, int width, int height)
    {
        Level = level;
        Map = new Obstacle[width, height];
    }

    // PROTOTYPE: the built world is kept, the game is played on a clone of it
    public GameWorld Clone(CloneMode mode) => mode == CloneMode.Deep ? DeepClone() : ShallowClone();

    // new object, but the map, zombies, items and levers are the same as in the original
    public GameWorld ShallowClone() => (GameWorld)MemberwiseClone();

    // everything that changes during the game is copied
    public GameWorld DeepClone()
    {
        var copy = ShallowClone();
        copy.Map = (Obstacle[,])Map.Clone();
        copy.Zombies = Zombies.Select(z => (Zombie)z.Clone()).ToList();
        copy.Items = Items.Select(i => (ItemEntity)i.Clone()).ToList();
        copy.Levers = Levers.Select(l => (Lever)l.Clone()).ToList();
        return copy;
    }

    // memory addresses, to compare deep and shallow clones
    public string Addresses()
    {
        return $"world {Address(this)}, map {Address(Map)}, zombies {Address(Zombies)}, items {Address(Items)}, lever {Address(Levers[0])}";
    }

    private static string Address(object o) => "0x" + Unsafe.As<object, nint>(ref o).ToString("X");

    public Player FindPlayer(int id) => Players.Find(p => p.Id == id);

    public bool IsInside(GridPos pos) => pos.X >= 0 && pos.Y >= 0 && pos.X < Width && pos.Y < Height;

    public Obstacle ObstacleAt(GridPos pos) => Map[pos.X, pos.Y];

    public bool IsClosedDoor(GridPos pos) => pos == Door && !DoorOpen;

    public bool CanPlayerEnter(Player player, GridPos pos)
    {
        return IsInside(pos)
            && !IsClosedDoor(pos)
            && player.Powers.Abilities.CanEnter(ObstacleAt(pos))
            && Players.All(p => p.Position != pos);
    }

    public char SymbolAt(GridPos pos)
    {
        if (pos == Door) return 'D';
        if (ExitTiles.Contains(pos)) return 'E';
        return ObstacleAt(pos)?.Symbol ?? '.';
    }
}
