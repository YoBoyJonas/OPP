using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World.Regions
{
    /// <summary>
    /// The transparent variant of the component: child management is declared for every area, so a client never
    /// needs to check whether it holds a tile or a region, but adding to a tile fails only at run time.
    /// </summary>
    [DesignPattern("Composite", "Component (transparent)")]
    public interface ITransparentMapArea : IMapArea
    {
        IReadOnlyList<IMapArea> Children { get; }

        void Add(IMapArea area);

        bool Remove(IMapArea area);
    }
}
