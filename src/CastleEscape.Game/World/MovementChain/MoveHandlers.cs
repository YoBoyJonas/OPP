using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World.MovementChain;

/// <summary>1. COL-1: the target must be on the map.</summary>
[DesignPattern("Chain of Responsibility", "ConcreteHandler")]
public sealed class BoundsHandler : MoveHandler
{
    protected override MoveDecision? Check(MoveRequest r) =>
        r.Level.Grid.InBounds(r.Target) ? null : MoveDecision.Reject(nameof(BoundsHandler), "outside the map");
}

/// <summary>2. Walls are never walkable.</summary>
[DesignPattern("Chain of Responsibility", "ConcreteHandler")]
public sealed class WallHandler : MoveHandler
{
    protected override MoveDecision? Check(MoveRequest r) =>
        r.Level.Grid.GetTerrain(r.Target) == TerrainKind.Wall ? MoveDecision.Reject(nameof(WallHandler), "wall") : null;
}

/// <summary>3. A door blocks until the exit mechanism has opened it.</summary>
[DesignPattern("Chain of Responsibility", "ConcreteHandler")]
public sealed class DoorHandler : MoveHandler
{
    protected override MoveDecision? Check(MoveRequest r) =>
        r.Level.Grid.GetTerrain(r.Target) == TerrainKind.Door && r.Level.Door is not { IsOpen: true }
            ? MoveDecision.Reject(nameof(DoorHandler), "door is closed")
            : null;
}

/// <summary>4. The player's current abilities (decorated by powers) must allow this terrain.</summary>
[DesignPattern("Chain of Responsibility", "ConcreteHandler")]
public sealed class AbilityHandler : MoveHandler
{
    protected override MoveDecision? Check(MoveRequest r)
    {
        var terrain = r.Level.Grid.GetTerrain(r.Target);
        return r.Player.Abilities.CanEnter(terrain)
            ? null
            : MoveDecision.Reject(nameof(AbilityHandler), $"{terrain} needs a power the player lacks");
    }
}

/// <summary>5. D7: never share a tile, never enter a tile another player stands on or steps into.</summary>
[DesignPattern("Chain of Responsibility", "ConcreteHandler")]
public sealed class PlayerClaimHandler : MoveHandler
{
    protected override MoveDecision? Check(MoveRequest r) =>
        r.ClaimedByOthers.Contains(r.Target) ? MoveDecision.Reject(nameof(PlayerClaimHandler), "claimed by another player") : null;
}

/// <summary>Builds the player movement chain in its fixed order.</summary>
public static class MoveChain
{
    public static MoveHandler CreatePlayerChain()
    {
        var first = new BoundsHandler();
        first.SetNext(new WallHandler())
            .SetNext(new DoorHandler())
            .SetNext(new AbilityHandler())
            .SetNext(new PlayerClaimHandler());
        return first;
    }
}