namespace CastleEscape;

public abstract class Zombie : Entity
{
    private double _moveProgress;
    private double _cooldownLeft;

    public ZombieDefinition Definition { get; }
    public GridPos SpawnTile { get; }
    public IZombieMovementStrategy Strategy { get; set; }

    protected Zombie(ZombieDefinition definition, GridPos spawn, IZombieMovementStrategy strategy)
    {
        Definition = definition;
        SpawnTile = spawn;
        Position = spawn;
        Strategy = strategy;
    }

    // TEMPLATE METHOD: the steps are fixed, subclasses change Speed and CanStepOn
    public void Update(GameWorld world, double seconds)
    {
        _cooldownLeft -= seconds;
        _moveProgress += seconds * Speed;
        if (_moveProgress < 1) return;
        _moveProgress -= 1;

        var next = Position.Move(Strategy.NextStep(this, world));
        if (CanEnter(next, world)) Position = next;
    }

    // a hit takes lives and sends the zombie back to its spawn tile
    public void OnContact(Player victim, GameEventPublisher events)
    {
        if (_cooldownLeft > 0) return;
        _cooldownLeft = Definition.AttackCooldownSeconds;
        _moveProgress = 0;
        Position = SpawnTile;
        victim.Health -= Definition.Damage;
        events.Publish(new GameEvent("LifeLost", victim.Id));
    }

    public bool CanEnter(GridPos pos, GameWorld world)
    {
        return world.IsInside(pos) && !world.IsClosedDoor(pos) && CanStepOn(world.ObstacleAt(pos));
    }

    protected abstract double Speed { get; }

    protected abstract bool CanStepOn(Obstacle obstacle);
}

// weak zombie: floor only
public sealed class DungeonZombie : Zombie
{
    public DungeonZombie(ZombieDefinition definition, GridPos spawn)
        : base(definition, spawn, ZombieStrategies.Create(definition.MovementStrategy)) { }

    protected override double Speed => Definition.Speed;

    protected override bool CanStepOn(Obstacle obstacle) => obstacle == null;
}

// strong zombie: faster, never greedy and can cross obstacles that do not block zombies
public sealed class CryptZombie : Zombie
{
    public CryptZombie(ZombieDefinition definition, GridPos spawn)
        : base(definition, spawn, ZombieStrategies.Create(definition.MovementStrategy))
    {
        if (Strategy is GreedyChaseStrategy) Strategy = new BfsChaseStrategy();
    }

    protected override double Speed => Definition.Speed * 1.2;

    protected override bool CanStepOn(Obstacle obstacle) => obstacle == null || !obstacle.BlocksZombies;
}
