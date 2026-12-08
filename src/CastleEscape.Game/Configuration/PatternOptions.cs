namespace CastleEscape.Game.Configuration;

/// <summary>Which copy the Prototype pattern makes of the pristine level.</summary>
public enum CloneMode
{
    Deep,
    Shallow
}

/// <summary>Active level provider proxy.</summary>
public enum LevelProxyMode { Protection, AddedFunctionality, LazyCreation }

public sealed class PatternOptions
{
    public const string SectionName = "Patterns";

    private volatile LevelProxyMode _levelProxyMode = LevelProxyMode.Protection;
    public LevelProxyMode LevelProxyMode { get => _levelProxyMode; set => _levelProxyMode = value; }

    public CloneMode PrototypeCloneMode { get; set; } = CloneMode.Deep;
}
