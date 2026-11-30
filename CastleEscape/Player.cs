namespace CastleEscape;

public enum Direction
{
    None, Up, Down, Left, Right
}

public record GridPos(int X, int Y)
{
    public static readonly Direction[] Directions = { Direction.Up, Direction.Down, Direction.Left, Direction.Right };

    public GridPos Move(Direction direction)
    {
        if (direction == Direction.Up) return new GridPos(X, Y - 1);
        if (direction == Direction.Down) return new GridPos(X, Y + 1);
        if (direction == Direction.Left) return new GridPos(X - 1, Y);
        if (direction == Direction.Right) return new GridPos(X + 1, Y);
        return this;
    }

    public int DistanceTo(GridPos other) => Math.Abs(X - other.X) + Math.Abs(Y - other.Y);
}

public class GameSettings
{
    public int ViewRadius { get; set; } = 5;
    public double MessageSeconds { get; set; } = 2;
    public CloneMode CloneMode { get; set; } = CloneMode.Deep;
    public string Preset { get; set; } // map from Content/presets, null = random levels
}

public class Player
{
    public int Id { get; }
    public string Name { get; }
    public Character Character { get; }
    public string ConnectionId { get; } // null when the player uses HTTP
    public int Health { get; set; } // lives
    public int Score { get; set; }
    public GridPos Position { get; set; }
    public Direction Facing { get; set; } = Direction.Right;
    public Direction Held { get; set; } // the key that is pressed now
    public double MoveCooldown { get; set; }
    public PowerManager Powers { get; private set; }

    // values at the start of the level, used by restart
    public int StartHealth { get; private set; }
    public int StartScore { get; private set; }

    public Player(int id, string name, Character character, string connectionId)
    {
        Id = id;
        Name = name;
        Character = character;
        ConnectionId = connectionId;
    }

    // new game
    public void Reset()
    {
        Health = Character.MaxHealth;
        Score = 0;
    }

    public void SaveStart()
    {
        StartHealth = Health;
        StartScore = Score;
    }

    public void LoadStart()
    {
        Health = StartHealth;
        Score = StartScore;
    }

    public void PlaceAt(GridPos start)
    {
        Position = start;
        Held = Direction.None;
        MoveCooldown = 0;
        Powers = new PowerManager(Character);
    }
}
