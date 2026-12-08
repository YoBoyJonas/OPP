using CastleEscape.Contracts;
using CastleEscape.Contracts.Patterns;
using CastleEscape.Game.Commands;
using CastleEscape.Game.Configuration;
using CastleEscape.Game.Content;
using CastleEscape.Game.Events;
using CastleEscape.Game.Sessions;

namespace CastleEscape.Game.PatternDemos;

public sealed class SingletonDemo : IPatternDemo
{
    public string Key => "singleton";
    public PatternDemoResponse Run(DemoOptions options)
    {
        var count = Math.Clamp(options.GetInt("threads", 64), 1, 128);
        var results = new ContentCatalog[count];
        Parallel.For(0, count, i => results[i] = ContentCatalog.Instance);
        var same = results.All(c => ReferenceEquals(c, results[0]));
        return new DemoTrace("Singleton").Line($"{count} parallel reads, same instance: {same}, creations: {ContentCatalog.InstanceCreations}")
            .Evidence("sameInstance", same).Evidence("creations", ContentCatalog.InstanceCreations).Done("Lazy<T> initializes the shared catalog once.");
    }
}

public sealed class ObserverDemo : IPatternDemo
{
    public string Key => "observer";
    public PatternDemoResponse Run(DemoOptions options)
    {
        var (session, a, _) = DemoWorld.PlayingSession(FacadeDemo.Map);
        var observed = new List<string>();
        var observer = new ClientNotificationObserver(e => observed.Add(e.Type));
        session.Attach(observer);
        session.RequestRestart(a.PlayerId);
        session.Tick(session.TickSeconds);
        session.Detach(observer);
        return new DemoTrace("Observer").Line("Observer received: " + string.Join(", ", observed))
            .Evidence("events", observed).Done("A real session publishes restart events to its attached observers.");
    }
}

public sealed class CommandDemo : IPatternDemo
{
    public string Key => "command";
    public PatternDemoResponse Run(DemoOptions options)
    {
        var (session, a, _) = DemoWorld.PlayingSession(FacadeDemo.Map);
        session.RequestRestart(a.PlayerId);
        session.Tick(session.TickSeconds);
        var undone = options.GetBool("undoRestart", true) ? session.UndoLastCommand(a.PlayerId) : null;
        return new DemoTrace("Command").Line($"Restart executed; undo result: {undone ?? "not requested"}")
            .Evidence("history", session.CommandHistory()).Done("Inputs are command objects that can be undone.");
    }
}
