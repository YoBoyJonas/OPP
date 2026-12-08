# State (P2)
`GameSession` is the Context. `ISessionState` supplies tick behavior and permissions. Eight stateless concrete states are nested in `GameSession.States.cs`. The enum remains the public wire contract; the mapping in `StateFor` creates no game behavior branches. Strategy selects an interchangeable algorithm; State models a lifecycle whose transitions depend on current game events.

```mermaid
stateDiagram-v2
    [*] --> WaitingForPlayers
    WaitingForPlayers --> CharacterSelect: second player joins
    CharacterSelect --> LoadingLevel: both choose
    LoadingLevel --> Playing: generation succeeds
    LoadingLevel --> Aborted: generation fails
    Playing --> Defeat: player loses all lives
    Playing --> LevelComplete: both reach exit
    LevelComplete --> LoadingLevel: next level
    LevelComplete --> Victory: last level
    WaitingForPlayers --> Aborted: leave
    CharacterSelect --> Aborted: leave
    Playing --> Aborted: leave or failure
    LevelComplete --> Aborted: leave
```
