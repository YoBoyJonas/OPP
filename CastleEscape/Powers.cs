namespace CastleEscape;

public class ActivePower
{
    public PowerGrant Grant { get; set; }
    public double TimeLeft { get; set; }
}

public class PowerManager
{
    private readonly Character _character;

    public List<ActivePower> Active { get; private set; } = new();
    public List<string> Combos { get; } = new();
    public IAbilities Abilities { get; private set; }

    public PowerManager(Character character)
    {
        _character = character;
        Rebuild();
    }

    // the same power again adds its time
    public void Gain(PowerGrant grant)
    {
        var old = Active.Find(p => p.Grant.Power == grant.Power);
        if (old == null) Active.Add(new ActivePower { Grant = grant, TimeLeft = grant.DurationSeconds });
        else old.TimeLeft += grant.DurationSeconds;
        Rebuild();
    }

    public void Update(double seconds)
    {
        foreach (var power in Active) power.TimeLeft -= seconds;
        if (Active.RemoveAll(p => p.TimeLeft <= 0) > 0) Rebuild();
    }

    // used for undo
    public List<ActivePower> Save() => Active.Select(p => new ActivePower { Grant = p.Grant, TimeLeft = p.TimeLeft }).ToList();

    public void Load(List<ActivePower> saved)
    {
        Active = saved;
        Rebuild();
    }

    // wraps the character in one decorator per power, then one per combo
    private void Rebuild()
    {
        Abilities = new CharacterAbilities(_character);
        Combos.Clear();

        foreach (var power in Active)
            Abilities = Wrap(power.Grant.Power, Abilities, power.Grant.Modifiers);

        foreach (var combo in ContentCatalog.Instance.Data.Combos)
        {
            if (!combo.RequiredPowers.All(name => Active.Any(p => p.Grant.Power == name))) continue;
            Abilities = Wrap(combo.Granted, Abilities, combo.Modifiers);
            Combos.Add(combo.Granted);
        }
    }

    private static IAbilities Wrap(string name, IAbilities inner, StatModifiers modifiers)
    {
        if (name == "Sprint") return new Sprint(inner, modifiers);
        if (name == "Swim") return new Swim(inner, modifiers);
        if (name == "Jump") return new Jump(inner, modifiers);
        if (name == "JumpDash") return new JumpDash(inner, modifiers);
        if (name == "FastSwim") return new FastSwim(inner, modifiers);
        throw new InvalidOperationException("No power " + name);
    }
}
