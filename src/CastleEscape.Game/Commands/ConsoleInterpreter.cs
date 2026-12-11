using CastleEscape.Contracts;
using CastleEscape.Game.Configuration;
using CastleEscape.Game.Content;
using CastleEscape.Game.Patterns;
using CastleEscape.Game.Sessions;

namespace CastleEscape.Game.Commands;

// Interpreter pattern: a tiny language for typed dev-console lines. A line is parsed into a tree of
// expressions, and interpreting the tree against a context yields the IGameCommand objects the
// Command pattern already queues, executes and undoes.
//
//   line      := statement { ";" statement }
//   statement := "move" direction | "give" power | "strategy" kind | "restart"
//   e.g.  "move right; give sprint"      "strategy bfs"

/// <summary>What expressions need to build commands: who is typing, a sequence source and game data.</summary>
public sealed record ConsoleContext(Guid PlayerId, Func<long> NextSequence, ContentCatalog Catalog, GameOptions Options);

/// <summary>A node of the parsed line. Interpreting it produces the commands it stands for.</summary>
[DesignPattern("Interpreter", "AbstractExpression")]
public interface IConsoleExpression
{
    IEnumerable<IGameCommand> Interpret(ConsoleContext context);
}

/// <summary><c>move &lt;direction&gt;</c>: holds a direction key (<c>none</c> releases it).</summary>
[DesignPattern("Interpreter", "TerminalExpression")]
public sealed class MoveExpression(Direction direction) : IConsoleExpression
{
    public IEnumerable<IGameCommand> Interpret(ConsoleContext context)
    {
        yield return new SetDirectionCommand(context.NextSequence(), context.PlayerId, direction);
    }
}

/// <summary><c>give &lt;power&gt;</c>: a base power without an item.</summary>
[DesignPattern("Interpreter", "TerminalExpression")]
public sealed class GiveExpression(PowerType power) : IConsoleExpression
{
    public IEnumerable<IGameCommand> Interpret(ConsoleContext context)
    {
        var grant = context.Catalog.Data.Consumables.Select(c => c.Grant).FirstOrDefault(g => g?.Power == power)
            ?? throw new GameException(GameErrorCode.InvalidRequest, $"No item grants {power}; only base powers can be given.");
        yield return new GivePowerCommand(context.NextSequence(), context.PlayerId, grant,
            grant.DurationSeconds ?? context.Options.PowerDurationSeconds, context.Options.MaxPowerStackLevel, context.Catalog.Data.Combos);
    }
}

/// <summary><c>strategy &lt;kind&gt;</c>: every zombie chases with this strategy.</summary>
[DesignPattern("Interpreter", "TerminalExpression")]
public sealed class StrategyExpression(MovementStrategyKind kind) : IConsoleExpression
{
    public IEnumerable<IGameCommand> Interpret(ConsoleContext context)
    {
        yield return new SetZombieStrategyCommand(context.NextSequence(), kind);
    }
}

/// <summary><c>restart</c>: restarts the level from its checkpoint.</summary>
[DesignPattern("Interpreter", "TerminalExpression")]
public sealed class RestartExpression : IConsoleExpression
{
    public IEnumerable<IGameCommand> Interpret(ConsoleContext context)
    {
        yield return new RestartLevelCommand(context.NextSequence(), context.PlayerId);
    }
}

/// <summary>Statements joined by <c>;</c>: interprets each child in order.</summary>
[DesignPattern("Interpreter", "NonterminalExpression")]
public sealed class SequenceExpression(IReadOnlyList<IConsoleExpression> statements) : IConsoleExpression
{
    /// <summary>The child expressions, in the order they were typed.</summary>
    public IReadOnlyList<IConsoleExpression> Statements => statements;

    public IEnumerable<IGameCommand> Interpret(ConsoleContext context) => statements.SelectMany(s => s.Interpret(context));
}

/// <summary>Turns a typed line into an expression tree. Throws <see cref="GameException"/> (InvalidRequest) on bad input.</summary>
public static class ConsoleParser
{
    public static IConsoleExpression Parse(string? line)
    {
        var statements = (line ?? "").Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(ParseStatement)
            .ToList();
        return statements.Count > 0 ? new SequenceExpression(statements) : throw Invalid("Type a command, e.g. 'move right' or 'give sprint'.");
    }

    private static IConsoleExpression ParseStatement(string statement)
    {
        var words = statement.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return (words[0].ToLowerInvariant(), words.Length) switch
        {
            ("move", 2) => new MoveExpression(ParseEnum<Direction>(words[1])),
            ("give", 2) => new GiveExpression(ParseEnum<PowerType>(words[1])),
            ("strategy", 2) => new StrategyExpression(ParseEnum<MovementStrategyKind>(words[1])),
            ("restart", 1) => new RestartExpression(),
            _ => throw Invalid($"Cannot understand '{statement}'. Try: move <direction>, give <power>, strategy <kind>, restart."),
        };
    }

    private static T ParseEnum<T>(string word) where T : struct, Enum =>
        !int.TryParse(word, out _) && Enum.TryParse<T>(word, ignoreCase: true, out var value) && Enum.IsDefined(value)
            ? value
            : throw Invalid($"'{word}' is not a valid {typeof(T).Name}. Use one of: {string.Join(", ", Enum.GetNames<T>())}.");

    private static GameException Invalid(string message) => new(GameErrorCode.InvalidRequest, message);
}