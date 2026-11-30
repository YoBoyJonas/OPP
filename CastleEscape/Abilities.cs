namespace CastleEscape;

// DECORATOR: obstacle == null means plain floor
public interface IAbilities
{
    bool CanEnter(Obstacle obstacle);
    double SpeedOn(Obstacle obstacle); // tiles per second
}

public class CharacterAbilities : IAbilities
{
    private readonly Character _character;

    public CharacterAbilities(Character character)
    {
        _character = character;
    }

    public bool CanEnter(Obstacle obstacle) => obstacle == null;

    public double SpeedOn(Obstacle obstacle)
    {
        var modifiers = _character.BaseModifiers;
        double speed = _character.BaseMoveSpeed * modifiers.MoveSpeedMultiplier;
        if (obstacle is Water) return speed * obstacle.SpeedMultiplier * modifiers.SwimSpeedMultiplier;
        if (obstacle is Pit) return speed * obstacle.SpeedMultiplier * _character.BaseJumpForce * modifiers.JumpForceMultiplier;
        return speed;
    }
}

public abstract class AbilityDecorator : IAbilities
{
    public IAbilities Inner { get; }
    protected StatModifiers Modifiers { get; }

    protected AbilityDecorator(IAbilities inner, StatModifiers modifiers)
    {
        Inner = inner;
        Modifiers = modifiers;
    }

    public virtual bool CanEnter(Obstacle obstacle) => Inner.CanEnter(obstacle);

    public virtual double SpeedOn(Obstacle obstacle) => Inner.SpeedOn(obstacle);
}

public class Sprint : AbilityDecorator
{
    public Sprint(IAbilities inner, StatModifiers modifiers) : base(inner, modifiers) { }

    public override double SpeedOn(Obstacle obstacle) => Inner.SpeedOn(obstacle) * Modifiers.MoveSpeedMultiplier;
}

public class Swim : AbilityDecorator
{
    public Swim(IAbilities inner, StatModifiers modifiers) : base(inner, modifiers) { }

    public override bool CanEnter(Obstacle obstacle) => obstacle is Water || Inner.CanEnter(obstacle);

    public override double SpeedOn(Obstacle obstacle)
    {
        if (obstacle is Water) return Inner.SpeedOn(obstacle) * Modifiers.SwimSpeedMultiplier;
        return Inner.SpeedOn(obstacle);
    }
}

public class Jump : AbilityDecorator
{
    public Jump(IAbilities inner, StatModifiers modifiers) : base(inner, modifiers) { }

    public override bool CanEnter(Obstacle obstacle) => obstacle is Pit || Inner.CanEnter(obstacle);

    public override double SpeedOn(Obstacle obstacle)
    {
        if (obstacle is Pit) return Inner.SpeedOn(obstacle) * Modifiers.JumpForceMultiplier;
        return Inner.SpeedOn(obstacle);
    }
}

// combo: Jump + Sprint, faster everywhere and even faster over pits
public class JumpDash : AbilityDecorator
{
    public JumpDash(IAbilities inner, StatModifiers modifiers) : base(inner, modifiers) { }

    public override double SpeedOn(Obstacle obstacle)
    {
        double speed = Inner.SpeedOn(obstacle) * Modifiers.MoveSpeedMultiplier;
        return obstacle is Pit ? speed * Modifiers.JumpForceMultiplier : speed;
    }
}

// combo: Swim + Sprint, water is faster than floor
public class FastSwim : AbilityDecorator
{
    public FastSwim(IAbilities inner, StatModifiers modifiers) : base(inner, modifiers) { }

    public override double SpeedOn(Obstacle obstacle)
    {
        if (obstacle is Water) return Inner.SpeedOn(null) * Modifiers.SwimSpeedMultiplier;
        return Inner.SpeedOn(obstacle);
    }
}
