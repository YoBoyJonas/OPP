namespace CastleEscape;

public abstract class ItemEntity : Entity
{
    public Consumable Definition { get; }
    public abstract char Symbol { get; }

    protected ItemEntity(Consumable definition, GridPos position)
    {
        Definition = definition;
        Position = position;
    }

    public abstract void Apply(Player player);
}

public class HealthItem : ItemEntity
{
    public HealthItem(Consumable definition, GridPos pos) : base(definition, pos) { }

    public override char Symbol => '+';

    public override void Apply(Player player)
    {
        player.Health = Math.Min(player.Health + Definition.HealthValue, player.Character.MaxHealth);
    }
}

public class RewardItem : ItemEntity
{
    public RewardItem(Consumable definition, GridPos pos) : base(definition, pos) { }

    public override char Symbol => '$';

    public override void Apply(Player player) => player.Score += Definition.ScoreValue;
}

public class PowerItem : ItemEntity
{
    public PowerItem(Consumable definition, GridPos pos) : base(definition, pos) { }

    public override char Symbol => 'P';

    public override void Apply(Player player) => player.Powers.Gain(Definition.Grant);
}

// FACTORY METHOD: each spawner creates its own kind of item
public abstract class ItemSpawner
{
    public void Spawn(GameWorld world, Consumable definition, GridPos pos)
    {
        world.Items.Add(CreateItem(definition, pos));
    }

    protected abstract ItemEntity CreateItem(Consumable definition, GridPos pos);
}

public class HealthItemSpawner : ItemSpawner
{
    protected override ItemEntity CreateItem(Consumable definition, GridPos pos) => new HealthItem(definition, pos);
}

public class RewardItemSpawner : ItemSpawner
{
    protected override ItemEntity CreateItem(Consumable definition, GridPos pos) => new RewardItem(definition, pos);
}

public class PowerItemSpawner : ItemSpawner
{
    protected override ItemEntity CreateItem(Consumable definition, GridPos pos) => new PowerItem(definition, pos);
}

public static class ItemSpawners
{
    public static ItemSpawner For(Consumable definition)
    {
        if (definition is Health) return new HealthItemSpawner();
        if (definition is Power) return new PowerItemSpawner();
        return new RewardItemSpawner();
    }

    public static void Spawn(GameWorld world, Consumable definition, GridPos pos)
    {
        For(definition).Spawn(world, definition, pos);
    }
}
