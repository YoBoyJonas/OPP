namespace CastleEscape;

// ITERATOR: one interface for three data structures (2D array, list, hash set)
public interface IGameIterator<T>
{
    bool HasNext();
    T Next();
}

// 2D map: tiles in a circle around the center, row by row
public class GridRadiusIterator : IGameIterator<GridPos>
{
    private readonly GameWorld _world;
    private readonly GridPos _center;
    private readonly int _radius;
    private int _x;
    private int _y;

    public GridRadiusIterator(GameWorld world, GridPos center, int radius)
    {
        _world = world;
        _center = center;
        _radius = radius;
        _x = center.X - radius;
        _y = center.Y - radius;
    }

    public bool HasNext()
    {
        for (; _y <= _center.Y + _radius; _y++, _x = _center.X - _radius)
        {
            for (; _x <= _center.X + _radius; _x++)
            {
                int dx = _x - _center.X;
                int dy = _y - _center.Y;
                if (dx * dx + dy * dy <= _radius * _radius && _world.IsInside(new GridPos(_x, _y))) return true;
            }
        }
        return false;
    }

    public GridPos Next()
    {
        if (!HasNext()) throw new InvalidOperationException("No more tiles");
        return new GridPos(_x++, _y);
    }
}

// list: by index
public class ListIterator<T> : IGameIterator<T>
{
    private readonly List<T> _list;
    private int _index;

    public ListIterator(List<T> list)
    {
        _list = list;
    }

    public bool HasNext() => _index < _list.Count;

    public T Next()
    {
        if (!HasNext()) throw new InvalidOperationException("No more elements");
        return _list[_index++];
    }
}

// hash set: has no index, so it uses the set's own enumerator
public class SetIterator<T> : IGameIterator<T>
{
    private HashSet<T>.Enumerator _enumerator;
    private bool _hasNext;

    public SetIterator(HashSet<T> set)
    {
        _enumerator = set.GetEnumerator();
        _hasNext = _enumerator.MoveNext();
    }

    public bool HasNext() => _hasNext;

    public T Next()
    {
        if (!HasNext()) throw new InvalidOperationException("No more elements");
        var current = _enumerator.Current;
        _hasNext = _enumerator.MoveNext();
        return current;
    }
}
