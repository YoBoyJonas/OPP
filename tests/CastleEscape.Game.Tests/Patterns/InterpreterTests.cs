using CastleEscape.Contracts;
using CastleEscape.Game.Commands;
using CastleEscape.Game.Configuration;
using CastleEscape.Game.Content;
using CastleEscape.Game.PatternDemos;
using CastleEscape.Game.Sessions;
using CastleEscape.Game.Tests.Sessions;

namespace CastleEscape.Game.Tests.Patterns;

public class InterpreterTests
{
    private static ConsoleContext Context()
    {
        long sequence = 0;
        return new ConsoleContext(Guid.NewGuid(), () => ++sequence, ContentCatalog.Instance, new GameOptions());
    }

    [Fact]
    public void Line_BecomesOneCommandPerStatement_InOrder()
    {
        var commands = ConsoleParser.Parse("move right; give sprint ; STRATEGY bfs; restart").Interpret(Context()).ToList();

        Assert.Equal(["SetDirection Right", "GivePower Sprint", "SetZombieStrategy Bfs", "RestartLevel"], commands.Select(c => c.Name));
        Assert.Equal([1L, 2, 3, 4], commands.Select(c => c.Sequence));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ;; ")]
    [InlineData("jump")]
    [InlineData("move")]
    [InlineData("move sideways")]
    [InlineData("move 2")]
    [InlineData("give jumpdash")] // a super power: no item grants it
    [InlineData("move right; fly")]
    public void BadLine_ThrowsInvalidRequest(string line)
    {
        var ex = Assert.Throws<GameException>(() => ConsoleParser.Parse(line).Interpret(Context()).ToList());
        Assert.Equal(GameErrorCode.InvalidRequest, ex.Code);
    }

    [Theory]
    [InlineData("move right; give sprint", 2)]
    [InlineData("move right; fly", 0)]
    public void Demo_ReportsHowManyCommandsWereQueued(string line, int expected)
    {
        var result = new InterpreterDemo().Run(new DemoOptions(new Dictionary<string, string> { ["line"] = line }));

        Assert.Equal(expected, result.Evidence["queued"]);
    }

    [Fact]
    public void Session_QueuesInterpretedCommands_AndTheyUndoLikeAnyOther()
    {
        var game = TestGame.Start(["########", "#1....2#", "########"]);

        var queued = game.Session.RunConsoleLine(game.P1.PlayerId, "move right; give sprint");
        game.Tick();

        Assert.Equal(2, queued);
        Assert.Equal(["SetDirection Right", "GivePower Sprint", "StartStep Right"], game.Session.CommandHistory().Select(c => c.Name));
        Assert.Equal("StartStep Right", game.Session.UndoLastCommand());
        Assert.Equal("GivePower Sprint", game.Session.UndoLastCommand());
    }
}