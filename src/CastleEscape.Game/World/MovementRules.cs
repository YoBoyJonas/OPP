using CastleEscape.Game.World.MovementChain;

namespace CastleEscape.Game.World;

/// <summary>
/// Every "may this entity enter that tile?" check (COL-1, COL-4, MOV-1, MOV-2, D7) in one place.
/// Player entry is a Chain of Responsibility (<see cref="MoveChain"/>).
/// </summary>
public static class MovementRules
{
    private static readonly MoveHandler PlayerChain = MoveChain.CreatePlayerChain();
    
    /// <param name="claimedByOthers">Tiles other players stand on or are stepping into (D7).</param>
    public static bool CanPlayerEnter(PlayerEntity player, GridPos target, LevelState level, IReadOnlyCollection<GridPos> claimedByOthers) =>
        DecidePlayerMove(player, target, level, claimedByOthers).Allowed;

    /// <summary>Same check, but says which handler of the chain refused.</summary>
    public static MoveDecision DecidePlayerMove(PlayerEntity player, GridPos target, LevelState level, IReadOnlyCollection<GridPos> claimedByOthers) =>
        PlayerChain.Handle(new MoveRequest(player, target, level, claimedByOthers));


    public static bool CanZombieEnter(GridPos target, LevelState level)
    {
        var tile = level.Grid.GetTile(target);
        return tile.Terrain switch
        {
            TerrainKind.Wall => false,
            TerrainKind.Door => level.Door is { IsOpen: true },
            TerrainKind.Water or TerrainKind.Pit => tile.Obstacle is { BlocksZombies: false },
            _ => true,
        };
    }

    /// <summary>
    /// Walkable with no powers at all. Used by generation to keep the critical path power-free (D5).
    /// </summary>
    public static bool IsWalkableWithoutPowers(Grid grid, GridPos pos, bool doorOpen) => grid.GetTerrain(pos) switch
    {
        TerrainKind.Floor or TerrainKind.Exit => true,
        TerrainKind.Door => doorOpen,
        _ => false,
    };
}
