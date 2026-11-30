namespace CastleEscape;

public abstract class Obstacle
{
    public abstract string Name { get; }
    public abstract char Symbol { get; }
    public abstract int MinSize { get; }
    public abstract int MaxSize { get; }
    public virtual bool BlocksZombies => true;
    public virtual double SpeedMultiplier => 1;
}

public abstract class Wall : Obstacle
{
    public override char Symbol => '#';
    public override int MinSize => 2;
    public override int MaxSize => 5;
}

public abstract class Water : Obstacle
{
    public override char Symbol => '~';
    public override int MinSize => 2;
    public override int MaxSize => 4;
    public override bool BlocksZombies => false;
    public override double SpeedMultiplier => 0.6;
}

public abstract class Pit : Obstacle
{
    public override char Symbol => 'O';
    public override int MinSize => 1;
    public override int MaxSize => 3;
}

// ABSTRACT FACTORY: every theme creates its own family of walls, water, pits and zombies
public interface IThemeFactory
{
    Wall CreateWall();
    Water CreateWater();
    Pit CreatePit();
    Zombie CreateZombie(ZombieDefinition definition, GridPos spawn);
}

public class DungeonThemeFactory : IThemeFactory
{
    public Wall CreateWall() => new StoneWall();
    public Water CreateWater() => new MurkyWater();
    public Pit CreatePit() => new SpikePit();
    public Zombie CreateZombie(ZombieDefinition definition, GridPos spawn) => new DungeonZombie(definition, spawn);
}

public class CryptThemeFactory : IThemeFactory
{
    public Wall CreateWall() => new BoneWall();
    public Water CreateWater() => new PoisonWater();
    public Pit CreatePit() => new AbyssPit();
    public Zombie CreateZombie(ZombieDefinition definition, GridPos spawn) => new CryptZombie(definition, spawn);
}

public static class ThemeFactories
{
    public static IThemeFactory For(string theme)
    {
        if (theme == "Dungeon") return new DungeonThemeFactory();
        if (theme == "Crypt") return new CryptThemeFactory();
        throw new InvalidOperationException("No theme " + theme);
    }
}

// dungeon family
public class StoneWall : Wall
{
    public override string Name => "Stone wall";
}

public class MurkyWater : Water
{
    public override string Name => "Murky water";
}

public class SpikePit : Pit
{
    public override string Name => "Spike pit";
}

// crypt family: slower to cross
public class BoneWall : Wall
{
    public override string Name => "Bone wall";
}

public class PoisonWater : Water
{
    public override string Name => "Poison water";
    public override double SpeedMultiplier => 0.45;
}

public class AbyssPit : Pit
{
    public override string Name => "Abyss";
    public override double SpeedMultiplier => 0.8;
}
