using CastleEscape.Contracts;
using CastleEscape.Game.Configuration;
using CastleEscape.Game.Content;
using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World;

[DesignPattern("Prototype", "ConcretePrototype")]
[DesignPattern("Visitor", "ObjectStructure")]
public class LevelState(LevelDefinition definition, int seed, Grid grid) : ILevelPrototype<LevelState>
{
    private readonly List<ItemEntity> _items = [];
    private readonly List<ZombieEntity> _zombies = [];
    private readonly List<Lever> _levers = [];
    private readonly List<GridPos> _exitTiles = [];
    private readonly List<GridPos> _startTiles = [];
    private readonly Dictionary<string, int> _idCounters = [];

    public LevelDefinition Definition { get; } = definition;
    public int Index => Definition.Index;
    public LevelTheme Theme => Definition.Theme;
    public int Seed { get; } = seed;
    public Grid Grid { get; } = grid;

    public ExitDoor? Door { get; private set; }

    public IReadOnlyList<ItemEntity> Items => _items;
    public IReadOnlyList<ZombieEntity> Zombies => _zombies;
    public IReadOnlyList<Lever> Levers => _levers;
    public IReadOnlyList<GridPos> ExitTiles => _exitTiles;

    public IReadOnlyList<GridPos> StartTiles => _startTiles;

    public string NextEntityId(string prefix)
    {
        var next = _idCounters.GetValueOrDefault(prefix) + 1;
        _idCounters[prefix] = next;
        return $"{prefix}-{next}";
    }

    public void AddItem(ItemEntity item) => _items.Add(item);
    public bool RemoveItem(ItemEntity item) => _items.Remove(item);
    public ItemEntity? ItemAt(GridPos pos) => _items.FirstOrDefault(i => i.Tile == pos);

    public void AddZombie(ZombieEntity zombie) => _zombies.Add(zombie);

    public void AddLever(Lever lever) => _levers.Add(lever);
    public Lever? LeverAt(GridPos pos) => _levers.FirstOrDefault(l => l.Tile == pos);

    public void SetDoor(ExitDoor door) => Door = door;

    public void AddExitTile(GridPos pos) => _exitTiles.Add(pos);
    public bool IsExitTile(GridPos pos) => _exitTiles.Contains(pos);

    /// <summary>Lets a visitor walk every item, lever and zombie, in that order.</summary>
    public void Accept(IEntityVisitor visitor)
    {
        foreach (var item in _items) item.Accept(visitor);
        foreach (var lever in _levers) lever.Accept(visitor);
        foreach (var zombie in _zombies) zombie.Accept(visitor);
    }

    public LevelState Clone(CloneMode mode) => mode == CloneMode.Deep ? DeepClone() : ShallowClone();

    /// <summary>Shares the grid, lists and entities with the original.</summary>
    public LevelState ShallowClone() => (LevelState)MemberwiseClone();

    /// <summary>Own grid, lists and entities; only immutable tiles and definitions are shared.</summary>
    public LevelState DeepClone()
    {
        var copy = new LevelState(Definition, Seed, Grid.Copy());
        copy._items.AddRange(_items.Select(i => (ItemEntity)i.CloneEntity()));
        copy._zombies.AddRange(_zombies.Select(z => (ZombieEntity)z.CloneEntity()));
        copy._levers.AddRange(_levers.Select(l => (Lever)l.CloneEntity()));
        copy._exitTiles.AddRange(_exitTiles);
        copy._startTiles.AddRange(_startTiles);
        foreach (var (prefix, count) in _idCounters)
        {
            copy._idCounters[prefix] = count;
        }
        copy.Door = (ExitDoor?)Door?.CloneEntity();
        return copy;
    }

    public void AddStartTile(GridPos pos)
    {
        if (_startTiles.Count == 2)
        {
            throw new InvalidOperationException("A level has exactly two start tiles.");
        }
        if (_startTiles.Contains(pos))
        {
            throw new InvalidOperationException($"Start tiles must be distinct (LVL-3); {pos} is used twice.");
        }
        _startTiles.Add(pos);
    }
}
