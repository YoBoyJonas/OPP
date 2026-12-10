using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World
{
    /// <summary>The exit door tile. Closed at level start; only the mediator opens or closes it.</summary>
    [DesignPattern("Mediator", "ConcreteColleague")]
    public class ExitDoor : Entity
    {
        public ExitDoor(string id, GridPos tile) : base(id, tile)
        {
        }

        public bool IsOpen { get; private set; }

        public void Open()
        {
            IsOpen = true;
        }

        public void Close()
        {
            IsOpen = false;
        }
    }
}
