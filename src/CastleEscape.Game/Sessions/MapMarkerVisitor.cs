using CastleEscape.Contracts;
using CastleEscape.Game.Content;
using CastleEscape.Game.Patterns;
using CastleEscape.Game.World;

namespace CastleEscape.Game.Sessions;

/// <summary>
/// Stamps each visited entity's legend character onto the map rows. Used by
/// <see cref="SnapshotMapper.ToRows"/>; a new map operation (statistics, scoring) is a new visitor, not a change to the entities.
/// </summary>
[DesignPattern("Visitor", "ConcreteVisitor")]
internal sealed class MapMarkerVisitor(char[][] chars) : IEntityVisitor
{
    public void Visit(ItemEntity item) => Mark(item.Tile, ItemChar(item));

    public void Visit(Lever lever) => Mark(lever.Tile, MapLegend.Lever);

    public void Visit(ZombieEntity zombie) => Mark(zombie.SpawnTile, MapLegend.ZombieSpawn);

    private void Mark(GridPos pos, char c) => chars[pos.Y][pos.X] = c;

    private static char ItemChar(ItemEntity item) => item.Kind switch
    {
        ConsumableKind.Health => MapLegend.HealthItem,
        ConsumableKind.Reward => MapLegend.RewardItem,
        _ => item.Definition.Grant?.Power switch
        {
            PowerType.Jump => MapLegend.JumpItem,
            PowerType.Sprint => MapLegend.SprintItem,
            _ => MapLegend.SwimItem,
        },
    };
}