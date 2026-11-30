using System.Text.Json.Serialization;

namespace CastleEscape;

public class StatModifiers
{
    public double MoveSpeedMultiplier { get; set; } = 1;
    public double JumpForceMultiplier { get; set; } = 1;
    public double SwimSpeedMultiplier { get; set; } = 1;
}

public class Character
{
    public string Id { get; set; }
    public string Name { get; set; }
    public int MaxHealth { get; set; }
    public double BaseMoveSpeed { get; set; } // tiles per second
    public double BaseJumpForce { get; set; } // speed multiplier over pits
    public StatModifiers BaseModifiers { get; set; } = new();
}

public class PowerCombo
{
    public string Id { get; set; }
    public string Name { get; set; }
    public List<string> RequiredPowers { get; set; } = new();
    public string Granted { get; set; }
    public StatModifiers Modifiers { get; set; } = new();
}

public class PowerGrant
{
    public string Power { get; set; }
    public double DurationSeconds { get; set; }
    public StatModifiers Modifiers { get; set; } = new();
}

// "type" in the JSON file picks the subclass
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(Health), "Health")]
[JsonDerivedType(typeof(Reward), "Reward")]
[JsonDerivedType(typeof(Power), "Power")]
public abstract class Consumable
{
    public string Id { get; set; }
    public string Name { get; set; }
    public PowerGrant Grant { get; set; }
    public int HealthValue { get; set; }
    public int ScoreValue { get; set; }
    public int SpawnWeight { get; set; }
}

public class Health : Consumable
{
}

public class Reward : Consumable
{
}

public class Power : Consumable
{
}

public class ZombieDefinition
{
    public string Id { get; set; }
    public string Name { get; set; }
    public double Speed { get; set; } // tiles per second
    public int Damage { get; set; }
    public double AttackCooldownSeconds { get; set; }
    public string MovementStrategy { get; set; }
}

public class Level
{
    public string Id { get; set; }
    public int Index { get; set; }
    public string Theme { get; set; }
    public int ObstacleCount { get; set; }
    public int ZombieCount { get; set; }
    public List<string> ZombieTable { get; set; } = new();
    public int PickupCount { get; set; }
    public List<string> ConsumableTable { get; set; } = new();
}

public class ContentData
{
    public List<Character> Characters { get; set; } = new();
    public List<Consumable> Consumables { get; set; } = new();
    public List<PowerCombo> Combos { get; set; } = new();
    public List<ZombieDefinition> Zombies { get; set; } = new();
    public List<Level> Levels { get; set; } = new();
}
