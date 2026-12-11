using CastleEscape.Contracts;
using CastleEscape.Contracts.Realtime;
using CastleEscape.Game.Patterns;
using CastleEscape.Game.World;

namespace CastleEscape.Game.Sessions
{
    /// <summary>Turns each visited entity into its state DTO for the tick message.</summary>
    [DesignPattern("Visitor", "ConcreteVisitor")]
    internal sealed class SnapshotVisitor : IEntityVisitor
    {
        private readonly List<ItemStateDto> _items;
        private readonly List<LeverStateDto> _levers;
        private readonly List<ZombieStateDto> _zombies;

        public SnapshotVisitor()
        {
            _items = new List<ItemStateDto>();
            _levers = new List<LeverStateDto>();
            _zombies = new List<ZombieStateDto>();
        }

        public ItemStateDto[] Items
        {
            get
            {
                return _items.ToArray();
            }
        }

        public LeverStateDto[] Levers
        {
            get
            {
                return _levers.ToArray();
            }
        }

        public ZombieStateDto[] Zombies
        {
            get
            {
                return _zombies.ToArray();
            }
        }

        public void Visit(ItemEntity item)
        {
            var kind = Enum.Parse<ItemKind>(item.Kind.ToString());
            _items.Add(new ItemStateDto(item.Id, item.Definition.Id, kind, item.Definition.Grant?.Power,
                item.Tile.X, item.Tile.Y));
        }

        public void Visit(Lever lever)
        {
            _levers.Add(new LeverStateDto(lever.Id, lever.Tile.X, lever.Tile.Y, lever.IsActive));
        }

        public void Visit(ZombieEntity zombie)
        {
            var (x, y) = zombie.RenderPosition;
            _zombies.Add(new ZombieStateDto(zombie.Id, zombie.Definition.Id, zombie.Tile.X, zombie.Tile.Y,
                Math.Round(x, 3), Math.Round(y, 3), zombie.Facing, zombie.Strategy.Kind));
        }
    }
}
