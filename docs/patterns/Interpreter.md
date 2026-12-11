# Interpreter: the dev console

**Category:** Behavioral · **Code:** `src/CastleEscape.Game/Commands/ConsoleInterpreter.cs`
**Demo:** `InterpreterDemo`: `dotnet run --project src/CastleEscape.PatternDemos -- interpreter --line "move right; fly"`
**Used by:** `GameSession.RunConsoleLine`, called by `POST /api/dev/sessions/{sessionId}/players/{playerId}/console`

## Problem in this game

The course requires commands typed in a console. A typed line is only text, while the game executes and undoes
`IGameCommand` objects. Something has to translate one into the other.

## The language

```
line      := statement { ";" statement }
statement := "move" direction | "give" power | "strategy" kind | "restart"
```

| Statement | Values | Command |
|---|---|---|
| `move <direction>` | Up, Down, Left, Right, None (releases the key) | `SetDirectionCommand` |
| `give <power>` | Jump, Sprint, Swim | `GivePowerCommand` |
| `strategy <kind>` | Greedy, Bfs, AStar, Predictive | `SetZombieStrategyCommand` |
| `restart` | | `RestartLevelCommand` |

Words are not case sensitive.

## Why Interpreter

Each grammar rule is one small class with the same `Interpret` method. A new statement is a new class and one line in
the parser. The alternative, one method that splits the text and does everything in a `switch`, mixes reading the
text with acting on it.

## Participants

| Role | Class |
|---|---|
| AbstractExpression | `IConsoleExpression` |
| TerminalExpression | `MoveExpression`, `GiveExpression`, `StrategyExpression`, `RestartExpression` |
| NonterminalExpression | `SequenceExpression` (the `;` rule) |
| Context | `ConsoleContext` (player, sequence numbers, content, options) |
| Client | `GameSession.RunConsoleLine` |

`ConsoleParser` builds the tree. It is a helper, not a role of the pattern.

## Diagram

```mermaid
classDiagram
    class IConsoleExpression {
        <<interface>>
        +Interpret(context) IEnumerable~IGameCommand~
    }
    IConsoleExpression <|.. MoveExpression
    IConsoleExpression <|.. GiveExpression
    IConsoleExpression <|.. StrategyExpression
    IConsoleExpression <|.. RestartExpression
    IConsoleExpression <|.. SequenceExpression
    SequenceExpression o-- IConsoleExpression : statements
    ConsoleParser ..> IConsoleExpression : builds
    GameSession ..> ConsoleParser : Parse(line)
    GameSession ..> ConsoleContext : creates
    IConsoleExpression ..> ConsoleContext : reads
```

## One line, step by step

`move right; give sprint`

1. `ConsoleParser.Parse` builds `Sequence(Move(Right), Give(Sprint))`.
2. `Interpret` asks each child for its commands, in order.
3. The commands are queued in `CommandProcessor`.
4. The next tick executes them. `/undo` reverses them like any other command.

The whole line is interpreted before anything is queued, so a bad line changes nothing. Unknown words fail while
parsing; `give jumpdash` parses, then fails while interpreting because no item grants that power.

## Try it

1. `POST /api/dev/quickstart` and copy `sessionId` and a `playerId`.
2. `POST /api/dev/sessions/{sessionId}/players/{playerId}/console` with `{ "line": "give sprint; move right" }`.

The dev endpoint exists only when `DevTools:Enabled` is true.

## Likely live changes at the defence

- **New statement** (for example `stop`): add an expression class and one `switch` arm in `ParseStatement`, and add
  it to the error message that lists the statements.
- **Nested rule** (for example `repeat 3 move right`): add a nonterminal that holds one `IConsoleExpression` and
  interprets it several times.
