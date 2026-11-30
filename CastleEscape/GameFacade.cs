namespace CastleEscape;

// FACADE: one simple class in front of the whole game
public class GameFacade
{
    private readonly GameSession _session;
    private readonly SessionStatisticsObserver _statistics = new();
    private readonly List<ClientNotifier> _stateNotifiers = new();

    public string SessionId => _session.Id;

    public GameFacade(GameSession session, SignalRClientChannel live, PollingBufferChannel buffered)
    {
        _session = session;

        _stateNotifiers.Add(new StateNotifier(live, 1));
        _stateNotifiers.Add(new StateNotifier(buffered, 10));

        var eventNotifiers = new List<ClientNotifier> { new EventNotifier(live), new EventNotifier(buffered) };
        session.Events.Attach(_statistics);
        session.Events.Attach(new ClientNotificationObserver(session.Id, eventNotifiers));
    }

    public List<Character> Characters() => ContentCatalog.Instance.Data.Characters;

    // starts again from level 1, players without a connection (HTTP) are removed
    public void NewGame(string preset)
    {
        if (string.IsNullOrEmpty(preset)) preset = null;
        else ContentLoader.ReadPreset(preset); // fails if there is no such map

        lock (_session.Sync)
        {
            _session.Settings.Preset = preset;
            _session.RemovePlayer(null);
            _session.StartGame();
        }
    }

    public int Join(string name, string characterId, string connId = null)
    {
        lock (_session.Sync) return _session.AddPlayer(name, characterId, connId).Id;
    }

    public void Leave(string connId)
    {
        lock (_session.Sync) _session.RemovePlayer(connId);
    }

    public void SubmitDirection(int playerId, Direction direction)
    {
        lock (_session.Sync) _session.SubmitDirection(playerId, direction);
    }

    public void Undo(int playerId)
    {
        lock (_session.Sync) _session.Undo(playerId);
    }

    public void Restart(int playerId) => Submit(new RestartLevelCommand(playerId, _session));

    public void GivePower(int playerId, string power)
    {
        var consumable = ContentCatalog.Instance.Data.Consumables.First(c => c.Grant?.Power == power);
        Submit(new GivePowerCommand(playerId, consumable.Grant));
    }

    public void SetZombieStrategy(int playerId, string strategy)
    {
        Submit(new SetZombieStrategyCommand(playerId, ZombieStrategies.Create(strategy)));
    }

    // used from the next level start or restart
    public void SetCloneMode(CloneMode mode)
    {
        lock (_session.Sync) _session.Settings.CloneMode = mode;
    }

    public void Tick(double dt)
    {
        lock (_session.Sync)
        {
            _session.Tick(dt);
            var state = GetState();
            foreach (var notifier in _stateNotifiers) _ = notifier.Notify(_session.Id, state);
        }
    }

    public GameState GetState()
    {
        lock (_session.Sync)
        {
            var world = _session.World;
            var visible = VisibleTiles(world);
            var state = new GameState
            {
                SessionId = _session.Id,
                Phase = _session.Phase.ToString(),
                Level = world.Level.Index,
                MaxLevel = _session.MaxLevel,
                Theme = world.Level.Theme,
                DoorOpen = world.DoorOpen,
                Rows = VisibleRows(world, visible),
                Statistics = _statistics.Summary(),
                History = _session.Commands.History().TakeLast(5).ToList()
            };

            foreach (var p in world.Players)
                state.Players.Add(new PlayerState
                {
                    Id = p.Id, Name = p.Name, X = p.Position.X, Y = p.Position.Y,
                    Health = p.Health, MaxHealth = p.Character.MaxHealth, Score = p.Score,
                    Powers = string.Join(" ", p.Powers.Active.Select(a => $"{a.Grant.Power}({a.TimeLeft:0}s)").Concat(p.Powers.Combos))
                });

            foreach (var z in InView(world.Zombies, visible))
                state.Zombies.Add(new EntityState { X = z.Position.X, Y = z.Position.Y, Info = z.Definition.Name });

            foreach (var i in InView(world.Items, visible))
                state.Items.Add(new EntityState { X = i.Position.X, Y = i.Position.Y, Info = i.Symbol.ToString() });

            foreach (var l in InView(world.Levers, visible))
                state.Levers.Add(new EntityState { X = l.Position.X, Y = l.Position.Y, Info = l.IsActive ? "on" : "off" });

            return state;
        }
    }

    private void Submit(IGameCommand command)
    {
        lock (_session.Sync) _session.SubmitCommand(command);
    }

    // fog of war: only what is near a player is sent
    private HashSet<GridPos> VisibleTiles(GameWorld world)
    {
        var visible = new HashSet<GridPos>();
        foreach (var player in world.Players)
        {
            var tiles = new GridRadiusIterator(world, player.Position, _session.Settings.ViewRadius);
            while (tiles.HasNext()) visible.Add(tiles.Next());
        }
        return visible;
    }

    private static List<T> InView<T>(List<T> entities, HashSet<GridPos> visible) where T : Entity
    {
        var result = new List<T>();
        var iterator = new ListIterator<T>(entities);
        while (iterator.HasNext())
        {
            var entity = iterator.Next();
            if (visible.Contains(entity.Position)) result.Add(entity);
        }
        return result;
    }

    private static List<string> VisibleRows(GameWorld world, HashSet<GridPos> visible)
    {
        var rows = new List<char[]>();
        for (int y = 0; y < world.Height; y++) rows.Add(new string(' ', world.Width).ToCharArray());

        var tiles = new SetIterator<GridPos>(visible);
        while (tiles.HasNext())
        {
            var pos = tiles.Next();
            rows[pos.Y][pos.X] = world.SymbolAt(pos);
        }
        return rows.Select(row => new string(row)).ToList();
    }
}

// simple data that is sent to clients
public class GameState
{
    public string SessionId { get; set; }
    public string Phase { get; set; }
    public int Level { get; set; }
    public int MaxLevel { get; set; }
    public string Theme { get; set; }
    public bool DoorOpen { get; set; }
    public List<string> Rows { get; set; } = new();
    public List<PlayerState> Players { get; set; } = new();
    public List<EntityState> Zombies { get; set; } = new();
    public List<EntityState> Items { get; set; } = new();
    public List<EntityState> Levers { get; set; } = new();
    public string Statistics { get; set; }
    public List<string> History { get; set; } = new();
}

public class PlayerState
{
    public int Id { get; set; }
    public string Name { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Health { get; set; }
    public int MaxHealth { get; set; }
    public int Score { get; set; }
    public string Powers { get; set; }
}

public class EntityState
{
    public int X { get; set; }
    public int Y { get; set; }
    public string Info { get; set; }
}
