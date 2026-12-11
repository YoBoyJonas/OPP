using CastleEscape.Contracts;
using CastleEscape.Contracts.Realtime;
using CastleEscape.Game.Content;
using CastleEscape.Game.Generation.Themes;
using CastleEscape.Game.Items;
using CastleEscape.Game.Sessions;
using CastleEscape.Game.World;

namespace CastleEscape.Game.Tests.Patterns;

public class VisitorTests
{
    private static ContentCatalog Catalog => ContentCatalog.Instance;

    private static LevelState NewLevel(int width = 8, int height = 4) => new(Catalog.GetLevel(1), seed: 1, new Grid(width, height));

    private static Consumable Item(ConsumableKind kind) => Catalog.Data.Consumables.First(c => c.Kind == kind);

    private static Consumable PowerItemOf(PowerType power) =>
        Catalog.Data.Consumables.First(c => c.Kind == ConsumableKind.Power && c.Grant?.Power == power);

    private static DungeonZombie Zombie(string id, GridPos spawn) => new(id, Catalog.Data.Zombies.First(), spawn);

    /// <summary>A visitor that only records which overload was called and on what.</summary>
    private sealed class RecordingVisitor : IEntityVisitor
    {
        public List<string> Calls { get; } = [];

        public void Visit(ItemEntity item) => Calls.Add($"item:{item.Id}");
        public void Visit(Lever lever) => Calls.Add($"lever:{lever.Id}");
        public void Visit(ZombieEntity zombie) => Calls.Add($"zombie:{zombie.Id}");
    }

    /// <summary>A second, unrelated operation over the same entities: proves a new visitor needs no change to them.</summary>
    private sealed class CountingVisitor : IEntityVisitor
    {
        public int Items { get; private set; }
        public int Levers { get; private set; }
        public int Zombies { get; private set; }

        public void Visit(ItemEntity item) => Items++;
        public void Visit(Lever lever) => Levers++;
        public void Visit(ZombieEntity zombie) => Zombies++;
    }

    [Fact]
    public void Accept_CallsTheVisitOverloadOfTheElementsOwnKind()
    {
        var level = NewLevel();
        var item = ItemSpawners.Spawn(level, Item(ConsumableKind.Reward), new GridPos(1, 1));
        var lever = new Lever("lever-1", new GridPos(2, 1));
        var zombie = Zombie("zombie-1", new GridPos(3, 1));

        var visitor = new RecordingVisitor();
        item.Accept(visitor);
        lever.Accept(visitor);
        zombie.Accept(visitor);

        Assert.Equal([$"item:{item.Id}", "lever:lever-1", "zombie:zombie-1"], visitor.Calls);
    }

    [Fact]
    public void AllItemSubclasses_ShareOneVisitOverload()
    {
        var level = NewLevel();
        var health = ItemSpawners.Spawn(level, Item(ConsumableKind.Health), new GridPos(1, 1));
        var reward = ItemSpawners.Spawn(level, Item(ConsumableKind.Reward), new GridPos(2, 1));
        var power = ItemSpawners.Spawn(level, Item(ConsumableKind.Power), new GridPos(3, 1));

        ItemEntity[] items = [health, reward, power];
        var visitor = new CountingVisitor();
        foreach (var item in items)
        {
            item.Accept(visitor);
        }

        Assert.Equal([typeof(HealthItem), typeof(RewardItem), typeof(PowerItem)], items.Select(i => i.GetType()));
        Assert.Equal(3, visitor.Items);
    }

    [Fact]
    public void LevelAccept_WalksItemsThenLeversThenZombies_EachExactlyOnce()
    {
        var level = NewLevel();
        level.AddZombie(Zombie("zombie-1", new GridPos(6, 2)));
        level.AddLever(new Lever("lever-1", new GridPos(2, 2)));
        var first = ItemSpawners.Spawn(level, Item(ConsumableKind.Reward), new GridPos(1, 1));
        var second = ItemSpawners.Spawn(level, Item(ConsumableKind.Health), new GridPos(2, 1));
        level.AddLever(new Lever("lever-2", new GridPos(3, 2)));

        var visitor = new RecordingVisitor();
        level.Accept(visitor);

        Assert.Equal(
            [$"item:{first.Id}", $"item:{second.Id}", "lever:lever-1", "lever:lever-2", "zombie:zombie-1"],
            visitor.Calls);
    }

    [Fact]
    public void LevelAccept_OnAnEmptyLevel_VisitsNothing()
    {
        var visitor = new RecordingVisitor();

        NewLevel().Accept(visitor);

        Assert.Empty(visitor.Calls);
    }

    [Fact]
    public void ANewOperation_IsANewVisitor_WithNoChangeToTheEntities()
    {
        var level = NewLevel();
        ItemSpawners.Spawn(level, Item(ConsumableKind.Reward), new GridPos(1, 1));
        ItemSpawners.Spawn(level, Item(ConsumableKind.Health), new GridPos(2, 1));
        level.AddLever(new Lever("lever-1", new GridPos(3, 1)));
        level.AddZombie(Zombie("zombie-1", new GridPos(4, 1)));

        var counts = new CountingVisitor();
        level.Accept(counts);

        Assert.Equal((2, 1, 1), (counts.Items, counts.Levers, counts.Zombies));
    }

    [Fact]
    public void MapMarkerVisitor_StampsTheLegendCharacterOfEveryEntityKind()
    {
        var level = NewLevel(width: 8, height: 2);
        ItemSpawners.Spawn(level, Item(ConsumableKind.Health), new GridPos(0, 0));
        ItemSpawners.Spawn(level, Item(ConsumableKind.Reward), new GridPos(1, 0));
        ItemSpawners.Spawn(level, PowerItemOf(PowerType.Jump), new GridPos(2, 0));
        ItemSpawners.Spawn(level, PowerItemOf(PowerType.Sprint), new GridPos(3, 0));
        ItemSpawners.Spawn(level, PowerItemOf(PowerType.Swim), new GridPos(4, 0));
        level.AddLever(new Lever("lever-1", new GridPos(5, 0)));
        level.AddZombie(Zombie("zombie-1", new GridPos(6, 0)));
        var chars = Enumerable.Range(0, 2).Select(_ => Enumerable.Repeat(MapLegend.Floor, 8).ToArray()).ToArray();

        level.Accept(new MapMarkerVisitor(chars));

        Assert.Equal("hrjswLZ.", new string(chars[0]));
        Assert.Equal("........", new string(chars[1]));   // nothing else is touched
    }

    [Fact]
    public void MapMarkerVisitor_MarksAZombieAtItsSpawnTile_NotWhereItStands()
    {
        var level = NewLevel(width: 4, height: 1);
        level.AddZombie(Zombie("zombie-1", new GridPos(2, 0)));
        var chars = new[] { "....".ToCharArray() };

        level.Accept(new MapMarkerVisitor(chars));

        Assert.Equal("..Z.", new string(chars[0]));
    }

    [Fact]
    public void ToRows_UsesTheVisitor_AndStillAddsTheStartTiles()
    {
        var level = NewLevel(width: 6, height: 1);
        ItemSpawners.Spawn(level, Item(ConsumableKind.Reward), new GridPos(1, 0));
        level.AddLever(new Lever("lever-1", new GridPos(2, 0)));
        level.AddZombie(Zombie("zombie-1", new GridPos(3, 0)));
        level.AddStartTile(new GridPos(0, 0));
        level.AddStartTile(new GridPos(5, 0));

        Assert.Equal(["1rLZ.2"], SnapshotMapper.ToRows(level));
    }

    [Fact]
    public void ToRows_IsTheSameForALevelAndItsDeepClone()
    {
        var level = NewLevel(width: 6, height: 1);
        ItemSpawners.Spawn(level, Item(ConsumableKind.Health), new GridPos(1, 0));
        level.AddLever(new Lever("lever-1", new GridPos(2, 0)));
        level.AddZombie(Zombie("zombie-1", new GridPos(3, 0)));

        Assert.Equal(SnapshotMapper.ToRows(level), SnapshotMapper.ToRows(level.DeepClone()));
    }

    [Fact]
    public void SnapshotVisitor_BuildsOneDtoPerEntity()
    {
        var level = NewLevel();
        ItemSpawners.Spawn(level, PowerItemOf(PowerType.Jump), new GridPos(1, 1));
        level.AddLever(new Lever("lever-1", new GridPos(2, 1)));
        level.AddZombie(Zombie("zombie-1", new GridPos(3, 1)));

        var snapshot = new SnapshotVisitor();
        level.Accept(snapshot);

        var item = Assert.Single(snapshot.Items);
        Assert.Equal((ItemKind.Power, PowerType.Jump, 1, 1), (item.Kind, item.Power, item.X, item.Y));
        Assert.Equal("lever-1", Assert.Single(snapshot.Levers).Id);
        Assert.Equal("zombie-1", Assert.Single(snapshot.Zombies).Id);
    }

    [Fact]
    public void LevelStatisticsVisitor_CountsEntitiesAndAddsUpTheirValues()
    {
        var level = NewLevel();
        var reward = Item(ConsumableKind.Reward);
        var health = Item(ConsumableKind.Health);
        ItemSpawners.Spawn(level, reward, new GridPos(1, 1));
        ItemSpawners.Spawn(level, reward, new GridPos(2, 1));
        ItemSpawners.Spawn(level, health, new GridPos(3, 1));
        ItemSpawners.Spawn(level, Item(ConsumableKind.Power), new GridPos(4, 1));
        level.AddLever(new Lever("lever-1", new GridPos(5, 1)));
        level.AddZombie(Zombie("zombie-1", new GridPos(6, 1)));

        var statistics = new LevelStatisticsVisitor();
        level.Accept(statistics);

        Assert.Equal((1, 2, 1), (statistics.HealthItems, statistics.RewardItems, statistics.PowerItems));
        Assert.Equal((1, 1), (statistics.Levers, statistics.Zombies));
        Assert.Equal(2 * reward.ScoreValue, statistics.AvailableScore);
        Assert.Equal(health.HealthValue, statistics.AvailableHealth);
    }
}
