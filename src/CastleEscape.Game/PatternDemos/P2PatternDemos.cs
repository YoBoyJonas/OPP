using System.Diagnostics;
using CastleEscape.Contracts;
using CastleEscape.Contracts.Patterns;
using CastleEscape.Game.Commands;
using CastleEscape.Game.Configuration;
using CastleEscape.Game.Generation;
using CastleEscape.Game.Sessions;
using CastleEscape.Game.World;

namespace CastleEscape.Game.PatternDemos;

public sealed class StateDemo : IPatternDemo
{
    public string Key => "state";
    public PatternDemoResponse Run(DemoOptions options)
    {
        var trace = new DemoTrace("State");
        var catalog = DemoWorld.Catalog;
        var session = new GameSession(Guid.NewGuid(), "DEMO01", catalog, new RowsLevelProvider(catalog, FacadeDemo.Map),
            new GameOptions { MaxLevel = 1, LevelTransitionSeconds = 0 }, 42);
        var phases = new List<string>();
        void Record() { phases.Add(session.Phase.ToString()); trace.Line(session.Phase.ToString()); }
        Record();
        var a = session.AddPlayer("Ana");
        var b = session.AddPlayer("Ben"); Record();
        session.SelectCharacter(a.PlayerId, "scout"); session.SelectCharacter(b.PlayerId, "scout"); Record();
        session.Tick(session.TickSeconds); Record();
        session.SkipLevel(); Record();
        session.Tick(session.TickSeconds); Record();
        return trace.Evidence("phases", phases).Evidence("finished", session.IsFinished)
            .Done("State objects handle lobby permissions, simulation and terminal states.");
    }
}

public sealed class ProxyDemo : IPatternDemo
{
    public string Key => "proxy";
    public PatternDemoResponse Run(DemoOptions options)
    {
        var trace = new DemoTrace("Proxy");
        var iterations = Math.Clamp(options.GetInt("iterations", 100), 1, 1000);
        var catalog = DemoWorld.Catalog;
        ILevelProvider Factory() => new LevelProvider(catalog, new GameOptions(), new GenerationOptions { PresetLevel = "tutorial" });
        var provider = Factory();
        var logged = 0;
        var protection = new ProtectionLevelProxy(() => provider, i => i is >= 1 and <= 10);
        var logging = new LoggingLevelProxy(() => provider, _ => logged++);
        var lazy = new LazyLevelProxy(Factory);
        trace.Line($"Lazy initialized before first call: {lazy.IsCreated}");
        lazy.CreateLevel(1, 42);
        trace.Line($"Lazy initialized after first call: {lazy.IsCreated}");
        var denied = false;
        try { protection.CreateLevel(0, 42); }
        catch (LevelGenerationException) { denied = true; }
        trace.Line($"Protection denied invalid level: {denied}");
        var results = new List<object>();
        foreach (var (name, subject) in new (string, ILevelProvider)[]
        {
            ("Direct", provider), ("Protection", protection), ("AddedFunctionality", logging), ("LazyCreation", lazy)
        })
        {
            // Warm up outside the measurement. Measure synchronous allocations on this thread, not retained RAM.
            subject.CreateLevel(1, 42);
            var before = GC.GetAllocatedBytesForCurrentThread();
            var start = Stopwatch.GetTimestamp();
            for (var i = 0; i < iterations; i++) subject.CreateLevel(1, 42);
            var ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            trace.Line($"{name}: {ms:F3} ms total, {bytes} allocated bytes ({iterations} iterations)");
            results.Add(new { mode = name, iterations, elapsedMs = ms, allocatedBytes = bytes });
        }
        var settings = new PatternOptions();
        var switching = new SwitchingLevelProvider(settings, Factory, i => i == 1, _ => { });
        foreach (var mode in Enum.GetValues<LevelProxyMode>())
        {
            settings.LevelProxyMode = mode;
            switching.CreateLevel(1, 42);
            trace.Line($"Switched at runtime to {mode}");
        }
        return trace.Evidence("iterations", iterations).Evidence("denied", denied).Evidence("lazyCreated", lazy.IsCreated)
            .Evidence("logCalls", logged).Evidence("measurements", results)
            .Done("Direct and three proxies measured over the same preset; allocations are not retained memory.");
    }
}

public sealed class MementoDemo : IPatternDemo
{
    public string Key => "memento";
    public PatternDemoResponse Run(DemoOptions options)
    {
        var trace = new DemoTrace("Memento");
        var level = DemoWorld.TutorialLevel();
        var (a, b) = DemoWorld.TwoPlayers(level);
        var world = new GameWorld([a, b], new GameOptions(), new PatternOptions());
        world.BeginLevel(level);
        var player = a.Entity!;
        player.AddScore(25);
        var grant = DemoWorld.Catalog.Data.Consumables.Select(c => c.Grant).First(g => g is not null)!;
        player.Powers.Gain(grant, 9, 3);
        world.LevelElapsed = 4;
        var restart = new RestartLevelCommand(1, a.PlayerId);
        trace.Line($"Before restart: score={player.Score}, powers={player.Powers.Active.Count}, time={world.LevelElapsed}");
        restart.Execute(world);
        trace.Line($"After restart: score={player.Score}, powers={player.Powers.Active.Count}, time={world.LevelElapsed}");
        restart.Undo(world);
        trace.Line($"After undo: score={player.Score}, powers={player.Powers.Active.Count}, time={world.LevelElapsed}");
        return trace.Evidence("score", player.Score).Evidence("powerSeconds", player.Powers.Get(grant.Power)?.RemainingSeconds)
            .Evidence("elapsed", world.LevelElapsed).Done("Restart command stores only the opaque GameWorld.IMemento; GameWorld alone reads its contents.");
    }
}
