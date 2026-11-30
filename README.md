# Castle Escape

A two-player co-op dungeon escape, built for KTU *T120B516 Object-Oriented Design* (fall 2026).
The server simulates the whole game 20 times a second; the browser only sends input and draws.

```bash
dotnet run --project CastleEscape        # http://localhost:5000, open it in two tabs
```

## The game

Ten levels (Dungeon 1–5, Crypt 6–10). Two players each pick a character with different lives and
speed. Both levers must be held at the same time to open the door, then both players must stand on
the exit. Zombies chase the nearest player and cost a life. Items give lives, points or temporary
powers: Swim (water), Jump (pits), Sprint. Two powers make a combo (JumpDash, FastSwim), the same
power again adds time. A player without lives ends the game; clearing level 10 wins it.

## Design patterns

| Pattern | Where |
|---|---|
| Singleton | `ContentCatalog` (locked, thread-safe) |
| Factory Method | `Items.cs`: `ItemSpawner.CreateItem` → Health/Reward/Power item |
| Abstract Factory | `Themes.cs`: `DungeonThemeFactory`, `CryptThemeFactory` → wall, water, pit, zombie |
| Strategy | `ZombieStrategies.cs`: Greedy, Bfs, AStar, Predictive |
| Observer | `Events.cs`: `GameEventPublisher` → statistics, client notifications |
| Builder | `LevelBuilders.cs`: `LevelDirector` with `RandomLevelBuilder`, `PresetLevelBuilder` |
| Prototype | `GameWorld.Clone(Deep/Shallow)`, used at level start and restart; addresses are printed to the console |
| Decorator | `Abilities.cs`: `CharacterAbilities` wrapped by Jump, Sprint, Swim, JumpDash, FastSwim |
| Command | `Commands.cs`: five commands, all with `Undo` |
| Adapter | `Serializers.cs`: `IMessageSerializer` over `JsonSerializer` and `DataContractSerializer` |
| Facade | `GameFacade`, used by the hub, the HTTP endpoints and the game loop |
| Bridge | `Notifiers.cs`: state/event notifiers × SignalR/polling channels |
| Template Method | `Zombies.cs`: `Zombie.Update` with sealed `DungeonZombie`, `CryptZombie` |
| Iterator | `Iterator.cs`: 2D map, list and hash set; used for the fog of war in `GameFacade.GetState` |

Defence switches: keys D/S choose the deep or shallow clone for the next restart, G/B/A/P change the
zombie strategy. `GameSettings` in `Player.cs` holds the view radius and the default clone mode.

## Deployment

`.github/workflows/main_castleescapeserver.yml` publishes `CastleEscape` to Azure on pushes to `main`.
