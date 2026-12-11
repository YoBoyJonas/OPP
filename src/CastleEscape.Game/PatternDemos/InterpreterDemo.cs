using CastleEscape.Contracts.Patterns;
using CastleEscape.Game.Commands;
using CastleEscape.Game.Sessions;

namespace CastleEscape.Game.PatternDemos;

/// <summary>Interpreter requirement: commands typed in a console. Runs one line through a real session.</summary>
public sealed class InterpreterDemo : IPatternDemo
{
    public const string DefaultLine = "move right; give sprint; strategy bfs";

    private static readonly string[] Map = ["########", "#1....2#", "########"];

    public string Key => "interpreter";

    public PatternDemoResponse Run(DemoOptions options)
    {
        var line = options.Get("line", DefaultLine);
        var trace = new DemoTrace("Interpreter");
        var (session, ana, _) = DemoWorld.PlayingSession(Map);

        trace.Line($"Typed: {line}");
        try
        {
            var tree = (SequenceExpression)ConsoleParser.Parse(line);
            var nodes = tree.Statements.Select(s => s.GetType().Name).ToArray();
            trace.Line($"1. Parse into a tree: {nameof(SequenceExpression)}");
            foreach (var node in nodes)
            {
                trace.Line($"     {node}");
            }

            var queued = session.RunConsoleLine(ana.PlayerId, line);
            trace.Line($"2. Interpret the tree: {queued} command(s) queued.");

            session.Tick(session.TickSeconds);
            var history = session.CommandHistory().Select(c => c.Name).ToArray();
            trace.Line($"3. After one tick the history is: {string.Join(", ", history)}.");

            var undone = session.UndoLastCommand();
            trace.Line($"4. Undo works as for any command: {undone}.");

            trace.Evidence("tree", nodes).Evidence("queued", queued).Evidence("history", history).Evidence("undone", undone);
        }
        catch (GameException ex)
        {
            trace.Line($"Rejected, nothing queued: {ex.Message}");
            trace.Evidence("queued", 0).Evidence("error", ex.Message);
        }

        return trace.Done("Each grammar rule is a class; interpreting the tree yields IGameCommand objects.");
    }
}
