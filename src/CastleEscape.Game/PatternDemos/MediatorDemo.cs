using CastleEscape.Contracts;
using CastleEscape.Contracts.Patterns;
using CastleEscape.Game.Configuration;
using CastleEscape.Game.Events;
using CastleEscape.Game.Generation;
using CastleEscape.Game.World;

namespace CastleEscape.Game.PatternDemos
{
    /// <summary>Mediator requirement: levers, the exit door and the exit zone talk only through <see cref="ExitMediator"/>.</summary>
    public sealed class MediatorDemo : IPatternDemo
    {
        /// <summary>Two levers (L), the exit door (D) below them and two exit tiles (E) behind it.</summary>
        private static readonly string[] Map =
        {
            "#########",
            "#1L...L2#",
            "#.......#",
            "####D####",
            "###.EE.##",
            "#########",
        };

        public string Key
        {
            get
            {
                return "mediator";
            }
        }

        public PatternDemoResponse Run(DemoOptions options)
        {
            var trace = new DemoTrace("Mediator");
            var catalog = DemoWorld.Catalog;
            var level = new RowsLevelProvider(catalog, Map).CreateLevel(1, seed: 0);
            var events = new List<GameEvent>();
            var mediator = new ExitMediator(level.Levers, level.Door, new ExitZone(level.ExitTiles), DoorMode.Latch, events);
            var ana = new PlayerEntity(Guid.NewGuid(), "Ana", catalog.GetCharacter("scout"), level.StartTiles[0]);
            var ben = new PlayerEntity(Guid.NewGuid(), "Ben", catalog.GetCharacter("scout"), level.StartTiles[1]);
            var players = new List<PlayerEntity> { ana, ben };
            var messages = new List<string>();

            trace.Line($"Colleagues: {level.Levers.Count} levers, the exit door, an exit zone of {level.ExitTiles.Count} tiles. "
                       + "Each knows only IExitMediator.");

            trace.Line($"1. Ana steps on {level.Levers[0].Id}.");
            ana.TeleportTo(level.Levers[0].Tile);
            mediator.UpdateLevers(players);
            TraceMessages(trace, events, messages);
            trace.Line($"   Door open: {level.Door!.IsOpen} (one lever is not enough).");

            trace.Line($"2. Ben steps on {level.Levers[1].Id}.");
            ben.TeleportTo(level.Levers[1].Tile);
            mediator.UpdateLevers(players);
            TraceMessages(trace, events, messages);
            trace.Line($"   Door open: {level.Door.IsOpen}.");

            trace.Line("3. Ana reaches the exit.");
            ana.TeleportTo(level.ExitTiles[0]);
            mediator.UpdateLevers(players);
            var complete = mediator.UpdateExit(players);
            TraceMessages(trace, events, messages);
            trace.Line($"   Level complete: {complete} (both players must stand on the exit). Door still open: {level.Door.IsOpen} (Latch).");

            trace.Line("4. Ben reaches the exit.");
            ben.TeleportTo(level.ExitTiles[1]);
            mediator.UpdateLevers(players);
            complete = mediator.UpdateExit(players);
            TraceMessages(trace, events, messages);
            trace.Line($"   Level complete: {complete}.");

            trace.Evidence("messages", messages.ToArray())
                .Evidence("doorOpen", level.Door.IsOpen)
                .Evidence("levelComplete", complete);
            return trace.Done("Levers and the exit zone report to ExitMediator; only the mediator opens the door and decides "
                              + "when the level is complete. No colleague references another.");
        }

        private static void TraceMessages(DemoTrace trace, List<GameEvent> events, List<string> messages)
        {
            foreach (var gameEvent in events)
            {
                var message = Describe(gameEvent);
                messages.Add(message);
                trace.Line($"   {message}");
            }
            events.Clear();
        }

        private static string Describe(GameEvent gameEvent)
        {
            if (gameEvent is LeverChanged lever)
            {
                return $"{lever.LeverId} -> mediator: LeverChanged ({lever.Message})";
            }
            if (gameEvent is DoorOpened)
            {
                return $"mediator -> door: Open() ({gameEvent.Message})";
            }
            if (gameEvent is DoorClosed)
            {
                return $"mediator -> door: Close() ({gameEvent.Message})";
            }
            if (gameEvent is PlayerReachedExit)
            {
                return $"exit zone -> mediator: ExitOccupancyChanged ({gameEvent.Message})";
            }
            return gameEvent.Message;
        }
    }
}
