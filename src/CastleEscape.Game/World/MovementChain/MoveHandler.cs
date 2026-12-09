using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World.MovementChain;

/// <summary>
/// Handler of the Chain of Responsibility: refuses the move itself or passes it to the next handler.
/// The end of the chain allows the move.
/// </summary>
[DesignPattern("Chain of Responsibility", "Handler")]
public abstract class MoveHandler
{
    private MoveHandler? _next;

    /// <summary>Links the next handler and returns it, so a chain can be written fluently.</summary>
    public MoveHandler SetNext(MoveHandler next) => _next = next;

    public MoveDecision Handle(MoveRequest request) =>
        Check(request) ?? _next?.Handle(request) ?? MoveDecision.Allow;

    /// <summary>Returns a rejection to stop the chain, or null to pass the request on.</summary>
    protected abstract MoveDecision? Check(MoveRequest request);
}