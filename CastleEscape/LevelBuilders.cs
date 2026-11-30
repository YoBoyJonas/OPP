namespace CastleEscape;

// BUILDER: builds a GameWorld step by step
public interface ILevelBuilder
{
    void BuildWalls();
    void PlaceExit();
    void PlaceObstacles();
    void PlaceStarts();
    void PlaceLevers();
    void PlaceItems();
    void PlaceZombies();
    GameWorld GetResult();
}

// knows the order of the steps
public class LevelDirector
{
    public GameWorld Construct(ILevelBuilder builder)
    {
        builder.BuildWalls();
        builder.PlaceExit();
        builder.PlaceObstacles();
        builder.PlaceStarts();
        builder.PlaceLevers();
        builder.PlaceItems();
        builder.PlaceZombies();
        return builder.GetResult();
    }
}

// a random level
public class RandomLevelBuilder : ILevelBuilder
{
    private const int Width = 24;
    private const int Height = 16;
    private const int LastFloorRow = Height - 4; // below it are the door and the exit
    private const int WallCount = 8;

    private readonly ContentCatalog _catalog = ContentCatalog.Instance;
    private readonly IThemeFactory _theme;
    private readonly GameWorld _world;
    private readonly Wall _wall;

    public RandomLevelBuilder(Level level)
    {
        _theme = ThemeFactories.For(level.Theme);
        _world = new GameWorld(level, Width, Height);
        _wall = _theme.CreateWall();
    }

    public void BuildWalls()
    {
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (x == 0 || x == Width - 1 || y == 0 || y > LastFloorRow)
                    _world.Map[x, y] = _wall;
    }

    public void PlaceExit()
    {
        _world.Door = new GridPos(Random.Shared.Next(2, Width - 3), LastFloorRow + 1);
        var exit = _world.Door.Move(Direction.Down);
        _world.ExitTiles.Add(exit);
        _world.ExitTiles.Add(exit.Move(Direction.Right));

        _world.Map[_world.Door.X, _world.Door.Y] = null;
        foreach (var tile in _world.ExitTiles) _world.Map[tile.X, tile.Y] = null;
    }

    // water and pits first, so at least one of them always fits
    public void PlaceObstacles()
    {
        var water = _theme.CreateWater();
        var pit = _theme.CreatePit();
        for (int i = 0; i < _world.Level.ObstacleCount; i++)
            PlaceObstacle(Random.Shared.Next(3) == 0 ? pit : water);
        for (int i = 0; i < WallCount; i++)
            PlaceObstacle(_wall);
    }

    // the top row never has obstacles
    public void PlaceStarts()
    {
        _world.StartTiles.Add(new GridPos(Random.Shared.Next(1, Width / 2 - 1), 1));
        _world.StartTiles.Add(new GridPos(Random.Shared.Next(Width / 2 + 1, Width - 1), 1));
    }

    public void PlaceLevers()
    {
        var first = RandomFreeTile(3);
        var second = RandomFreeTile(3);
        while (second.DistanceTo(first) < 6) second = RandomFreeTile(3);

        _world.Levers.Add(new Lever { Position = first });
        _world.Levers.Add(new Lever { Position = second });
    }

    public void PlaceItems()
    {
        var table = _world.Level.ConsumableTable.Select(_catalog.GetConsumable).ToList();
        for (int i = 0; i < _world.Level.PickupCount; i++)
            ItemSpawners.Spawn(_world, PickByWeight(table), RandomFreeTile(1));
    }

    public void PlaceZombies()
    {
        var table = _world.Level.ZombieTable;
        for (int i = 0; i < _world.Level.ZombieCount; i++)
        {
            var definition = _catalog.GetZombie(table[Random.Shared.Next(table.Count)]);
            _world.Zombies.Add(_theme.CreateZombie(definition, RandomFreeTile(5)));
        }
    }

    public GameWorld GetResult() => _world;

    // a straight line of tiles at a random place
    private void PlaceObstacle(Obstacle obstacle)
    {
        for (int attempt = 0; attempt < 100; attempt++)
        {
            int length = Random.Shared.Next(obstacle.MinSize, obstacle.MaxSize + 1);
            var direction = Random.Shared.Next(2) == 0 ? Direction.Right : Direction.Down;
            var cells = new List<GridPos> { RandomTile() };
            while (cells.Count < length) cells.Add(cells.Last().Move(direction));

            if (!cells.All(HasSpaceAround)) continue;
            foreach (var cell in cells) _world.Map[cell.X, cell.Y] = obstacle;
            return;
        }
    }

    // obstacles never touch each other or the walls, so every floor tile can be reached without powers
    private bool HasSpaceAround(GridPos pos)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                var near = new GridPos(pos.X + dx, pos.Y + dy);
                if (!_world.IsInside(near) || _world.ObstacleAt(near) != null) return false;
            }
        return true;
    }

    private static GridPos RandomTile()
    {
        return new GridPos(Random.Shared.Next(1, Width - 1), Random.Shared.Next(1, LastFloorRow + 1));
    }

    private GridPos RandomFreeTile(int minDistanceFromStart)
    {
        while (true)
        {
            var tile = RandomTile();
            if (_world.ObstacleAt(tile) == null
                && _world.StartTiles.All(s => s.DistanceTo(tile) >= minDistanceFromStart)
                && _world.Levers.All(l => l.Position != tile)
                && _world.Items.All(i => i.Position != tile)
                && _world.Zombies.All(z => z.Position != tile))
                return tile;
        }
    }

    private static Consumable PickByWeight(List<Consumable> list)
    {
        int roll = Random.Shared.Next(list.Sum(c => c.SpawnWeight));
        foreach (var consumable in list)
        {
            roll -= consumable.SpawnWeight;
            if (roll < 0) return consumable;
        }
        return list[0];
    }
}

// a level from a hand-made map in Content/presets
public class PresetLevelBuilder : ILevelBuilder
{
    private readonly ContentCatalog _catalog = ContentCatalog.Instance;
    private readonly IThemeFactory _theme;
    private readonly GameWorld _world;
    private readonly string[] _rows;

    public PresetLevelBuilder(Level level, string[] rows)
    {
        _theme = ThemeFactories.For(level.Theme);
        _world = new GameWorld(level, rows[0].Length, rows.Length);
        _rows = rows;
    }

    public void BuildWalls() => Fill('#', _theme.CreateWall());

    public void PlaceExit()
    {
        _world.Door = Find('D')[0];
        _world.ExitTiles.AddRange(Find('E'));
    }

    public void PlaceObstacles()
    {
        Fill('~', _theme.CreateWater());
        Fill('O', _theme.CreatePit());
    }

    public void PlaceStarts()
    {
        _world.StartTiles.Add(Find('1')[0]);
        _world.StartTiles.Add(Find('2')[0]);
    }

    public void PlaceLevers()
    {
        foreach (var pos in Find('L')) _world.Levers.Add(new Lever { Position = pos });
    }

    public void PlaceItems()
    {
        SpawnAll('h', "health-potion");
        SpawnAll('r', "gold-coin");
        SpawnAll('j', "jump-boots");
        SpawnAll('s', "sprint-elixir");
        SpawnAll('w', "swim-fins");
    }

    public void PlaceZombies()
    {
        var definition = _catalog.GetZombie(_world.Level.ZombieTable[0]);
        foreach (var pos in Find('Z')) _world.Zombies.Add(_theme.CreateZombie(definition, pos));
    }

    public GameWorld GetResult() => _world;

    private void SpawnAll(char symbol, string consumableId)
    {
        foreach (var pos in Find(symbol)) ItemSpawners.Spawn(_world, _catalog.GetConsumable(consumableId), pos);
    }

    private void Fill(char symbol, Obstacle obstacle)
    {
        foreach (var pos in Find(symbol)) _world.Map[pos.X, pos.Y] = obstacle;
    }

    private List<GridPos> Find(char symbol)
    {
        var found = new List<GridPos>();
        for (int y = 0; y < _rows.Length; y++)
            for (int x = 0; x < _rows[y].Length; x++)
                if (_rows[y][x] == symbol) found.Add(new GridPos(x, y));
        return found;
    }
}
