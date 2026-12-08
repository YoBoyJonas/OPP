using CastleEscape.Game.Configuration;
using CastleEscape.Game.Patterns;
using CastleEscape.Game.World;

namespace CastleEscape.Game.Generation;

[DesignPattern("Proxy", "ProtectionProxy")]
public sealed class ProtectionLevelProxy(Func<ILevelProvider> subject, Func<int, bool> allowed) : ILevelProvider
{
    public LevelState CreateLevel(int levelIndex, int seed)
    {
        if (!allowed(levelIndex))
            throw new LevelGenerationException(levelIndex, ["Level access denied by protection proxy."]);
        return subject().CreateLevel(levelIndex, seed);
    }
}

[DesignPattern("Proxy", "LoggingProxy")]
public sealed class LoggingLevelProxy(Func<ILevelProvider> subject, Action<string> log) : ILevelProvider
{
    public LevelState CreateLevel(int levelIndex, int seed)
    {
        log($"Creating level {levelIndex} (seed {seed})");
        return subject().CreateLevel(levelIndex, seed);
    }
}

[DesignPattern("Proxy", "VirtualProxy")]
public sealed class LazyLevelProxy(Func<ILevelProvider> factory) : ILevelProvider
{
    private readonly Lazy<ILevelProvider> _subject = new(factory);
    public bool IsCreated => _subject.IsValueCreated;
    public LevelState CreateLevel(int levelIndex, int seed) => _subject.Value.CreateLevel(levelIndex, seed);
}

[DesignPattern("Proxy", "Client")]
public sealed class SwitchingLevelProvider : ILevelProvider
{
    private readonly PatternOptions _options;
    private readonly ILevelProvider _protection, _logging, _lazy;

    public SwitchingLevelProvider(PatternOptions options, Func<ILevelProvider> factory, Func<int, bool> allowed, Action<string> log)
    {
        _options = options;
        // Authorization is enforced in every mode; logging and lazy creation never bypass it.
        var shared = new Lazy<ILevelProvider>(factory);
        _protection = new ProtectionLevelProxy(() => shared.Value, allowed);
        _logging = new LoggingLevelProxy(() => _protection, log);
        var lazy = new LazyLevelProxy(factory);
        _lazy = new ProtectionLevelProxy(() => lazy, allowed);
    }

    public LevelState CreateLevel(int levelIndex, int seed) => (_options.LevelProxyMode switch
    {
        LevelProxyMode.Protection => _protection,
        LevelProxyMode.AddedFunctionality => _logging,
        LevelProxyMode.LazyCreation => _lazy,
        _ => throw new ArgumentOutOfRangeException(nameof(_options.LevelProxyMode))
    }).CreateLevel(levelIndex, seed);
}
