using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World
{
    /// <summary>The exit tiles of a level and the players standing still on them. Reports arrivals and departures.</summary>
    [DesignPattern("Mediator", "ConcreteColleague")]
    public class ExitZone
    {
        private readonly IReadOnlyList<GridPos> _tiles;
        private readonly HashSet<Guid> _playersOnExit;
        private IExitMediator? _mediator;

        public ExitZone(IReadOnlyList<GridPos> tiles)
        {
            _tiles = tiles;
            _playersOnExit = new HashSet<Guid>();
        }

        public void SetMediator(IExitMediator mediator)
        {
            _mediator = mediator;
        }

        public bool Holds(Guid playerId)
        {
            return _playersOnExit.Contains(playerId);
        }

        public void CheckPlayers(IReadOnlyList<PlayerEntity> players)
        {
            foreach (var player in players)
            {
                var onExit = !player.IsMoving && _tiles.Contains(player.Tile);
                bool changed;
                if (onExit)
                {
                    changed = _playersOnExit.Add(player.PlayerId);
                }
                else
                {
                    changed = _playersOnExit.Remove(player.PlayerId);
                }

                if (changed && _mediator != null)
                {
                    _mediator.ExitOccupancyChanged(this, player);
                }
            }
        }

        internal Guid[] CapturePlayers()
        {
            return _playersOnExit.ToArray();
        }

        internal void RestorePlayers(IEnumerable<Guid> players)
        {
            _playersOnExit.Clear();
            _playersOnExit.UnionWith(players);
        }
    }
}
