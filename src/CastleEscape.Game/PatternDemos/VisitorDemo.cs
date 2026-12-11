using CastleEscape.Contracts;
using CastleEscape.Contracts.Patterns;
using CastleEscape.Game.Content;
using CastleEscape.Game.Sessions;
using CastleEscape.Game.World;

namespace CastleEscape.Game.PatternDemos
{
    /// <summary>Visitor requirement: three visitors run three operations over the same entities.</summary>
    public sealed class VisitorDemo : IPatternDemo
    {
        public string Key
        {
            get
            {
                return "visitor";
            }
        }

        public PatternDemoResponse Run(DemoOptions options)
        {
            var trace = new DemoTrace("Visitor");
            var level = DemoWorld.TutorialLevel();

            trace.Line("1. MapMarkerVisitor draws the entities onto an empty map:");
            var chars = new char[level.Grid.Height][];
            for (var y = 0; y < level.Grid.Height; y++)
            {
                chars[y] = new string(MapLegend.Floor, level.Grid.Width).ToCharArray();
            }
            level.Accept(new MapMarkerVisitor(chars));
            foreach (var row in chars)
            {
                trace.Line($"   {new string(row)}");
            }

            var snapshot = new SnapshotVisitor();
            level.Accept(snapshot);
            trace.Line($"2. SnapshotVisitor builds the network DTOs: {snapshot.Items.Length} items, "
                       + $"{snapshot.Levers.Length} levers, {snapshot.Zombies.Length} zombies.");

            var statistics = new LevelStatisticsVisitor();
            level.Accept(statistics);
            trace.Line($"3. LevelStatisticsVisitor adds up the level: score on offer {statistics.AvailableScore}, "
                       + $"lives on offer {statistics.AvailableHealth}, power items {statistics.PowerItems}.");

            trace.Evidence("items", snapshot.Items.Length)
                .Evidence("levers", statistics.Levers)
                .Evidence("zombies", statistics.Zombies)
                .Evidence("availableScore", statistics.AvailableScore)
                .Evidence("availableHealth", statistics.AvailableHealth);
            return trace.Done("Three visitors, one Accept: no entity class changes when an operation is added.");
        }
    }
}
