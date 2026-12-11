using System.Reflection;
using CastleEscape.Contracts.Patterns;

namespace CastleEscape.Game.Patterns;

/// <summary>
/// The 12 P1 patterns: what each solves here and who owns it. Participants come from
/// <see cref="DesignPatternAttribute"/> by reflection, so they always match the code.
/// </summary>
public static class PatternCatalog
{
    private sealed record Info(string Key, string Name, string Category, string Owner, string Problem, string Requirement, string HowMet);

    private const string A = "Student A (world creation)";
    private const string B = "Student B (gameplay rules)";
    private const string C = "Student C (infrastructure / networking)";
    private const string D = "Student D (session orchestration)";

    private static readonly Info[] Infos =
    [
        new("singleton", "Singleton", "Creational", C,
            "Content is loaded from JSON once and must be one shared, immutable instance for all sessions, generators and endpoints.",
            "Show that it is thread-safe.",
            "ContentCatalog.Instance uses Lazy<T> with ExecutionAndPublication. The demo starts N threads through a Barrier: 1 distinct instance, 1 creation. A naive holder in the same demo creates several."),
        new("factory-method", "Factory Method", "Creational", B,
            "The level builder must place different item kinds without knowing the concrete item classes.",
            "At least 3 classes in the product family.",
            "ItemSpawner.Spawn() calls the factory method CreateItem(); HealthItemSpawner, RewardItemSpawner and PowerItemSpawner create HealthItem, RewardItem and PowerItem."),
        new("abstract-factory", "Abstract Factory", "Creational", A,
            "Levels 1-5 are Dungeon, 6-10 Crypt. Each theme needs a consistent family of walls, water, pits and zombies; mixing families is a bug.",
            "At least 2 concrete factories, at least 3 classes per family.",
            "DungeonThemeFactory and CryptThemeFactory each create a family of 4: wall, water, pit and zombie, with real gameplay differences. Plain classes, demo in the console app only."),
        new("builder", "Builder", "Creational", A,
            "A level has many ordered construction steps with constraints (GEN-1..3, D5), and needs both random and hand-made deterministic variants.",
            "At least 2 concrete builders.",
            "LevelDirector runs the same steps on ProceduralLevelBuilder and PresetLevelBuilder; LevelProvider validates and retries with a new seed. Plain classes, demo in the console app only."),
        new("prototype", "Prototype", "Creational", A,
            "Restart must restore exactly the generated layout (items back, zombies home, levers off, door closed) without regenerating.",
            "Compare deep and shallow copies and report memory addresses; be able to switch the implementation at the defence.",
            "LevelState.DeepClone/ShallowClone; the demo reports ReferenceEquals, hash codes and addresses, then shows the shallow-copy restart bug. Switch: Patterns:PrototypeCloneMode."),
        new("strategy", "Strategy", "Behavioral", B,
            "Zombie types chase differently, and the behaviour must be swappable at runtime.",
            "At least 4 strategy classes.",
            "Greedy, BFS, A* and Predictive chase strategies behind IZombieMovementStrategy; swappable per zombie at runtime."),
        new("decorator", "Decorator", "Structural", B,
            "Powers are temporary, stack, and combine into super powers: abilities = base character + whatever is active now.",
            "At least 3 decoration levels.",
            "PowerManager rebuilds CharacterAbilities wrapped in one decorator per power level plus combo decorators, e.g. FastSwim(Sprint(Sprint(Swim(base))))."),
        new("observer", "Observer", "Behavioral", D,
            "Clients, statistics, logs and sound cues all react to the same gameplay facts; the simulation must not know about them.",
            "Show how it works with a sequence diagram.",
            "GameEventPublisher notifies ClientNotificationObserver and SessionStatisticsObserver. Sequence diagram in docs/patterns/Observer.md."),
        new("facade", "Facade", "Structural", D,
            "The hub, REST endpoints and the console demo would each have to orchestrate registry, generation, loop and commands themselves.",
            "At least 2 client classes and at least 3 subsystem classes.",
            "GameFacade is used by GameHub, SessionsController, GameplayController, GameLoopService and the console demo, over four subsystems: SessionRegistry, GameLoopScheduler, GameSession and ContentCatalog. Level generation and the command queue sit behind GameSession."),
        new("command", "Command", "Behavioral", D,
            "Inputs arrive asynchronously and must be applied at a fixed point in the tick; some must be reverted (conflicts, restart mistakes, debugging).",
            "Commands must support undo().",
            "IGameCommand.Execute/Undo; CommandProcessor queues, executes and keeps history. The later of two same-tile steps is undone (D7); Dev undo-last-command."),
        new("adapter", "Adapter", "Structural", C,
            "NET-2 allows JSON or XML; the rest of the code needs one small interface, but the two .NET serializers have large, incompatible APIs.",
            "Adapter and adaptee have different numbers of methods.",
            "IMessageSerializer (3 members) adapts System.Text.Json.JsonSerializer and DataContractSerializer, which have many more public methods (counted in the demo)."),
        new("bridge", "Bridge", "Structural", C,
            "Two independent axes, kind of update (state or events) and delivery channel (SignalR or polling), would multiply into classes.",
            "At least 2 abstractions and 2 implementations; explain the difference from Strategy and Adapter.",
            "StateNotifier and EventNotifier (abstractions) over SignalRClientChannel and PollingBufferChannel (implementors): 2 + 2 classes cover all 4 combinations."),
        new("state", "State", "Behavioral", "P2 (State, Proxy, Memento)",
            "Session behaviour changes with the lifecycle.", "At least four states and a state diagram.",
            "Eight concrete session states handle ticks and permissions."),
        new("proxy", "Proxy", "Structural", "P2 (State, Proxy, Memento)",
            "Control, log and defer access to the level generator.", "Three switchable proxy modes; time and allocation measurements.",
            "SwitchingLevelProvider uses protection, logging and lazy creation; ProxyDemo measures all modes."),
        new("memento", "Memento", "Behavioral", "P2 (State, Proxy, Memento)",
            "Undo a restart without exposing the world's mutable data.", "Secure opaque snapshot and restoration.",
            "GameWorld saves private WorldMemento snapshots; RestartLevelCommand holds only IMemento."),
        new("chain-of-responsibility", "Chain of Responsibility", "Behavioral", "P2 (Chain of Responsibility)",
            "A player step passes many independent checks (map edge, wall, door, powers, other players) that must stay ordered and easy to extend.",
            "Chain of at least 4 handlers.",
            "MovementRules passes a MoveRequest to BoundsHandler -> WallHandler -> DoorHandler -> AbilityHandler -> PlayerClaimHandler; the first refusal stops the chain."),
        new("composite", "Composite", "Structural", "P2 (Composite, Flyweight, Mediator)",
            "Water, pit and exit tiles form patches that clients want to count and query like a single tile.",
            "Tree of leaves and composites; switch between the safe and the transparent variant.",
            "IMapArea is implemented by TileArea (leaf) and MapRegion (composite); LevelRegions builds Level -> Water, Pits, Exit -> patches -> tiles, shown in the level preview. ITransparentMapArea is the transparent variant."),
        new("flyweight", "Flyweight", "Structural", "P2 (Composite, Flyweight, Mediator)",
            "A large grid would allocate one tile object per cell although most cells share the same terrain and obstacle.",
            "Measure performance and memory with and without the pattern.",
            "TileFactory hands out one shared Tile per terrain and obstacle; the position stays in the Grid cell. FlyweightDemo compares distinct objects, allocated bytes and time."),
        new("mediator", "Mediator", "Behavioral", "P2 (Composite, Flyweight, Mediator)",
            "Levers, the door and the exit must cooperate without knowing each other.",
            "Mediator between at least 3 different classes.",
            "ExitMediator coordinates Lever, ExitDoor and ExitZone: colleagues only report to IExitMediator, which holds the DOOR and exit rules."),
        new("visitor", "Visitor", "Behavioral", "P2 (Visitor)",
            "Drawing the map, building network state and totalling a level are separate operations over the same items, levers and zombies.",
            "At least 3 visitor classes.",
            "MapMarkerVisitor (preview rows), SnapshotVisitor (tick state) and LevelStatisticsVisitor (counts and score) implement IEntityVisitor."),
        new("interpreter", "Interpreter", "Behavioral", "P2 (Interpreter)",
            "Commands typed in a console are text, but the game only executes IGameCommand objects.",
            "Used for commands typed in a console.",
            "ConsoleParser builds a tree of IConsoleExpression objects (4 terminal, 1 nonterminal); Interpret() turns it into commands. Used by the Dev console endpoint."),
    ];

    public static IEnumerable<string> Keys => Infos.Select(i => i.Key);

    /// <summary>Every pattern with its participants found in the given assemblies.</summary>
    public static PatternDto[] Describe(params Assembly[] assemblies)
    {
        var participants = assemblies
            .SelectMany(SafeTypes)
            .SelectMany(t => t.GetCustomAttributes<DesignPatternAttribute>().Select(a => (Type: t, Attribute: a)))
            .ToList();

        return Infos.Select(info => new PatternDto(
            info.Key, info.Name, info.Category, info.Owner, info.Problem, info.Requirement, info.HowMet,
            $"docs/patterns/{info.Name.Replace(" ", "")}.md",
            $"/api/patterns/{info.Key}/demo",
            participants
                .Where(p => p.Attribute.Pattern == info.Name)
                .OrderBy(p => p.Attribute.Role).ThenBy(p => p.Type.Name)
                .Select(p => new PatternParticipantDto(TypeName(p.Type), p.Attribute.Role, p.Attribute.SourceFile))
                .ToArray())).ToArray();
    }

    private static string TypeName(Type type) =>
        type.IsGenericType ? $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(",", type.GetGenericArguments().Select(a => a.Name))}>" : type.Name;

    private static IEnumerable<Type> SafeTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.OfType<Type>();
        }
    }
}
