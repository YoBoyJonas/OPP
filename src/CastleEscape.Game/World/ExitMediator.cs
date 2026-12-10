using CastleEscape.Game.Configuration;
using CastleEscape.Game.Events;
using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World
{
    /// <summary>
    /// Holds the exit rules of one level (DOOR-1, DOOR-2, D1, D2): levers report to it, it opens or closes the door,
    /// and it decides when both players have escaped. A new mediator is made for every level the world starts or restores.
    /// </summary>
    [DesignPattern("Mediator", "ConcreteMediator")]
    public class ExitMediator : IExitMediator
    {
        private readonly IReadOnlyList<Lever> _levers;
        private readonly ExitDoor? _door;
        private readonly ExitZone _exitZone;
        private readonly DoorMode _doorMode;
        private readonly List<GameEvent> _events;

        public ExitMediator(IReadOnlyList<Lever> levers, ExitDoor? door, ExitZone exitZone, DoorMode doorMode,
            List<GameEvent> events)
        {
            _levers = levers;
            _door = door;
            _exitZone = exitZone;
            _doorMode = doorMode;
            _events = events;

            foreach (var lever in levers)
            {
                lever.SetMediator(this);
            }
            exitZone.SetMediator(this);
        }

        /// <summary>Lets every lever look at where the players stand; a lever that changes reports back.</summary>
        public void UpdateLevers(IReadOnlyList<PlayerEntity> players)
        {
            foreach (var lever in _levers)
            {
                lever.CheckPlayers(players);
            }
        }

        /// <summary>Lets the exit zone look at the players. Returns true when the level is complete.</summary>
        public bool UpdateExit(IReadOnlyList<PlayerEntity> players)
        {
            _exitZone.CheckPlayers(players);

            // DOOR-2: complete only when both players stand on exit tiles at the same time.
            if (players.Count != 2)
            {
                return false;
            }
            foreach (var player in players)
            {
                if (!_exitZone.Holds(player.PlayerId))
                {
                    return false;
                }
            }
            return true;
        }

        public void LeverChanged(Lever lever, PlayerEntity? player)
        {
            if (player != null)
            {
                _events.Add(new LeverChanged(player.PlayerId, $"{player.Name} pulled {lever.Id}.", lever.Id, true));
            }
            else
            {
                _events.Add(new LeverChanged(null, $"{lever.Id} was released.", lever.Id, false));
            }

            UpdateDoor();
        }

        public void ExitOccupancyChanged(ExitZone zone, PlayerEntity player)
        {
            if (zone.Holds(player.PlayerId))
            {
                _events.Add(new PlayerReachedExit(player.PlayerId, $"{player.Name} reached the exit."));
            }
        }

        internal Guid[] CapturePlayersOnExit()
        {
            return _exitZone.CapturePlayers();
        }

        internal void RestorePlayersOnExit(IEnumerable<Guid> players)
        {
            _exitZone.RestorePlayers(players);
        }

        private void UpdateDoor()
        {
            if (_door == null)
            {
                return;
            }

            var shouldBeOpen = AllLeversActive();
            if (_doorMode == DoorMode.Latch && _door.IsOpen)
            {
                shouldBeOpen = true;
            }

            if (shouldBeOpen == _door.IsOpen)
            {
                return;
            }

            if (shouldBeOpen)
            {
                _door.Open();
                _events.Add(new DoorOpened(null, "The exit door is open!", _doorMode));
            }
            else
            {
                _door.Close();
                _events.Add(new DoorClosed(null, "The exit door closed.", _doorMode));
            }
        }

        private bool AllLeversActive()
        {
            if (_levers.Count < 2)
            {
                return false;
            }
            foreach (var lever in _levers)
            {
                if (!lever.IsActive)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
