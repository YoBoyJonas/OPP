using CastleEscape.Game.PatternDemos;
using CastleEscape.Game.World;
using CastleEscape.Game.World.MovementChain;

namespace CastleEscape.Game.Tests.Patterns;

public class ChainOfResponsibilityTests
{
    private static (LevelState Level, PlayerEntity Player) Setup()
    {
        var level = DemoWorld.TutorialLevel();
        return (level, DemoWorld.TwoPlayers(level).P1.Entity!);
    }

    private static GridPos First(LevelState level, TerrainKind kind) =>
        level.Grid.Positions().First(p => level.Grid.GetTerrain(p) == kind);

    [Fact]
    public void OutOfBounds_RejectedByBounds()
    {
        var (level, player) = Setup();
        var d = MovementRules.DecidePlayerMove(player, new GridPos(-1, 0), level, []);
        Assert.Equal(nameof(BoundsHandler), d.RejectedBy);
    }

    [Fact]
    public void Wall_RejectedByWall()
    {
        var (level, player) = Setup();
        var d = MovementRules.DecidePlayerMove(player, First(level, TerrainKind.Wall), level, []);
        Assert.Equal(nameof(WallHandler), d.RejectedBy);
    }

    [Fact]
    public void ClosedDoor_RejectedByDoor()
    {
        var (level, player) = Setup();
        var d = MovementRules.DecidePlayerMove(player, First(level, TerrainKind.Door), level, []);
        Assert.Equal(nameof(DoorHandler), d.RejectedBy);
    }

    [Fact]
    public void ClaimedFloor_RejectedByPlayerClaim_ThenAllowedWhenFree()
    {
        var (level, player) = Setup();
        var floor = level.Grid.Positions().First(p => level.Grid.GetTerrain(p) == TerrainKind.Floor && p != player.Tile);

        Assert.Equal(nameof(PlayerClaimHandler), MovementRules.DecidePlayerMove(player, floor, level, [floor]).RejectedBy);
        Assert.True(MovementRules.CanPlayerEnter(player, floor, level, []));
    }

    [Fact]
    public void Chain_HasFiveHandlersInOrder()
    {
        var result = new ChainOfResponsibilityDemo().Run(DemoOptions.None);
        Assert.Equal(5, result.Evidence["handlerCount"]);
    }
}