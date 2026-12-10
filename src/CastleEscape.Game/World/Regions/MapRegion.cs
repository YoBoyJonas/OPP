using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World.Regions
{
    /// <summary>A named group of map areas, e.g. one water pool or all pits of a level.</summary>
    [DesignPattern("Composite", "Composite")]
    public class MapRegion : ITransparentMapArea
    {
        private readonly List<IMapArea> _children;

        public MapRegion(string name)
        {
            Name = name;
            _children = new List<IMapArea>();
        }

        public string Name { get; }

        public IReadOnlyList<IMapArea> Children
        {
            get
            {
                return _children;
            }
        }

        public void Add(IMapArea area)
        {
            _children.Add(area);
        }

        public bool Remove(IMapArea area)
        {
            return _children.Remove(area);
        }

        public int TileCount()
        {
            var total = 0;
            foreach (var child in _children)
            {
                total += child.TileCount();
            }
            return total;
        }

        public bool Contains(GridPos pos)
        {
            foreach (var child in _children)
            {
                if (child.Contains(pos))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
