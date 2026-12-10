using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World
{
    /// <summary>A lever; active while a player stands on it (DOOR-1, D2). Reports every change to the mediator.</summary>
    [DesignPattern("Mediator", "ConcreteColleague")]
    public class Lever : Entity, IVisitableEntity
    {
        private IExitMediator? _mediator;

        public Lever(string id, GridPos tile) : base(id, tile)
        {
        }

        public bool IsActive { get; private set; }

        public void SetMediator(IExitMediator mediator)
        {
            _mediator = mediator;
        }

        public void CheckPlayers(IReadOnlyList<PlayerEntity> players)
        {
            PlayerEntity? standing = null;
            foreach (var player in players)
            {
                if (player.Tile == Tile)
                {
                    standing = player;
                    break;
                }
            }

            var active = standing != null;
            if (active == IsActive)
            {
                return;
            }

            IsActive = active;
            if (_mediator != null)
            {
                _mediator.LeverChanged(this, standing);
            }
        }

        public void Accept(IEntityVisitor visitor)
        {
            visitor.Visit(this);
        }
    }
}
