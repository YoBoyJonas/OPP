using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World
{
    /// <summary>What the exit colleagues can report. They know only this interface, never each other.</summary>
    [DesignPattern("Mediator", "Mediator")]
    public interface IExitMediator
    {
        /// <param name="player">The player who pulled the lever; null when it was released.</param>
        void LeverChanged(Lever lever, PlayerEntity? player);

        void ExitOccupancyChanged(ExitZone zone, PlayerEntity player);
    }
}
