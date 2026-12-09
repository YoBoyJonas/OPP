namespace CastleEscape.Game.World.MovementChain;

/// <summary>Everything a handler needs to judge "may this player enter that tile?".</summary>
public sealed record MoveRequest(PlayerEntity Player, GridPos Target, LevelState Level, IReadOnlyCollection<GridPos> ClaimedByOthers);

/// <summary>Outcome of the chain: allowed, or which handler refused and why.</summary>
public sealed record MoveDecision(bool Allowed, string? RejectedBy = null, string? Reason = null)
{
    public static readonly MoveDecision Allow = new(true);
    public static MoveDecision Reject(string handler, string reason) => new(false, handler, reason);
}