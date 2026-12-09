using CastleEscape.Contracts;
using CastleEscape.Contracts.Patterns;
using CastleEscape.Game.World;
using CastleEscape.Game.World.MovementChain;

namespace CastleEscape.Game.PatternDemos;

/// <summary>Chain of Responsibility requirement: at least 4 handlers. Probes the real player movement chain.</summary>
public sealed class ChainOfResponsibilityDemo : IPatternDemo
{
    public string Key => "chain-of-responsibility";

    public PatternDemoResponse Run(DemoOptions options)
    {
        var level = DemoWorld.TutorialLevel();
        var (p1, p2) = DemoWorld.TwoPlayers(level);
        var player = p1.Entity!;
        var none = Array.Empty<GridPos>();
        var trace = new DemoTrace("Chain of Responsibility");
        var results = new List<Dictionary<string, object?>>();

        void Probe(string label, GridPos target, IReadOnlyCollection<GridPos> claimed)
        {
            var d = MovementRules.DecidePlayerMove(player, target, level, claimed);
            var outcome = d.Allowed ? "allowed (end of chain)" : $"rejected by {d.RejectedBy}: {d.Reason}";
            trace.Line($"{label,-26} {target,-8} -> {outcome}");
            results.Add(new() { ["case"] = label, ["target"] = target.ToString(), ["allowed"] = d.Allowed, ["rejectedBy"] = d.RejectedBy });
        }

        GridPos? Find(Func<GridPos, bool> match) => level.Grid.Positions().Where(match).Cast<GridPos?>().FirstOrDefault();

        Probe("outside the map", new GridPos(-1, 0), none);
        if (Find(p => level.Grid.GetTerrain(p) == TerrainKind.Wall) is { } wall) Probe("wall", wall, none);
        if (Find(p => level.Grid.GetTerrain(p) == TerrainKind.Door) is { } door) Probe("closed door", door, none);
        if (Find(p => level.Grid.GetTerrain(p) == TerrainKind.Water) is { } water) Probe("water without Swim", water, none);
        if (Find(p => level.Grid.GetTerrain(p) == TerrainKind.Floor && p != player.Tile) is { } floor)
        {
            Probe("floor claimed by Ben", floor, [floor]);
            Probe("free floor", floor, none);
        }

        var handlers = new[] { nameof(BoundsHandler), nameof(WallHandler), nameof(DoorHandler), nameof(AbilityHandler), nameof(PlayerClaimHandler) };
        trace.Evidence("handlers", handlers).Evidence("handlerCount", handlers.Length).Evidence("probes", results);
        return trace.Done($"{handlers.Length} handlers in a fixed order; the first to refuse stops the chain, MovementRules only calls the head.");
    }
}