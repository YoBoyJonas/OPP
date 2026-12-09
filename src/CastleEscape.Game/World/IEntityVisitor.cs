using CastleEscape.Game.Patterns;

namespace CastleEscape.Game.World;

/// <summary>
/// Visitor pattern: one operation over the level's placed entities, written once per operation
/// instead of once per entity class. One <c>Visit</c> overload per element kind.
/// </summary>
[DesignPattern("Visitor", "Visitor")]
public interface IEntityVisitor
{
    void Visit(ItemEntity item);
    void Visit(Lever lever);
    void Visit(ZombieEntity zombie);
}

/// <summary>An entity that lets a visitor in. Each implementer calls the <c>Visit</c> overload for its own type.</summary>
[DesignPattern("Visitor", "Element")]
public interface IVisitableEntity
{
    void Accept(IEntityVisitor visitor);
}