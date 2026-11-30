namespace CastleEscape;

public enum SessionPhase
{
    WaitingForPlayers, Playing, LevelComplete, Victory, Defeat
}

public class GameSession
{
    private readonly ContentCatalog _catalog;
    private readonly List<Player> _players = new();
    private GameWorld _prototype; // the level as it was built
    private int _nextPlayerId = 1;
    private double _wait;

    public string Id { get; }
    public GameWorld World { get; set; }
    public SessionPhase Phase { get; private set; }
    public GameSettings Settings { get; } = new();
    public GameEventPublisher Events { get; } = new();
    public CommandProcessor Commands { get; } = new();
    public object Sync { get; } = new(); // web requests and the game loop run on different threads

    public int MaxLevel => _catalog.Data.Levels.Count;

    public GameSession()
    {
        _catalog = ContentCatalog.Instance;
        Id = "castle";
        StartGame();
    }

    public void StartGame()
    {
        foreach (var player in _players) player.Reset();
        LoadLevel(1);
    }

    public void LoadLevel(int index)
    {
        var level = _catalog.GetLevel(index);
        ILevelBuilder builder = Settings.Preset == null
            ? new RandomLevelBuilder(level)
            : new PresetLevelBuilder(level, ContentLoader.ReadPreset(Settings.Preset));

        _prototype = new LevelDirector().Construct(builder);
        _prototype.Players = _players;

        Commands.Clear();
        foreach (var player in _players) player.SaveStart();
        PlayOnClone();
        Phase = _players.Count == 2 ? SessionPhase.Playing : SessionPhase.WaitingForPlayers;
        Events.Publish(new GameEvent("LevelStarted", 0));
    }

    // the same level from the start, with the lives and score from the start
    public void RestartLevel(int playerId)
    {
        foreach (var player in _players) player.LoadStart();
        PlayOnClone();
        Events.Publish(new GameEvent("LevelRestarted", playerId));
    }

    private void PlayOnClone()
    {
        World = _prototype.Clone(Settings.CloneMode);
        for (int i = 0; i < _players.Count; i++) _players[i].PlaceAt(World.StartTiles[i]);

        Console.WriteLine($"Original: {_prototype.Addresses()}");
        Console.WriteLine($"{Settings.CloneMode} clone: {World.Addresses()}");
    }

    // the game starts when the second player joins
    public Player AddPlayer(string name, string characterId, string connId)
    {
        if (_players.Count == 2) throw new InvalidOperationException("The game already has two players");
        if (string.IsNullOrWhiteSpace(name)) throw new InvalidOperationException("Enter a name");

        var player = new Player(_nextPlayerId++, name, _catalog.GetCharacter(characterId), connId);
        _players.Add(player);
        Events.Publish(new GameEvent("PlayerJoined", player.Id));
        StartGame();
        return player;
    }

    public void RemovePlayer(string connId)
    {
        if (_players.RemoveAll(p => p.ConnectionId == connId) == 0) return;
        Events.Publish(new GameEvent("PlayerLeft", 0));
        StartGame();
    }

    public void SubmitDirection(int playerId, Direction direction)
    {
        var player = World.FindPlayer(playerId);
        if (player == null || Phase != SessionPhase.Playing) return;
        player.Held = direction;
        QueueStep(player);
    }

    public void SubmitCommand(IGameCommand command)
    {
        if (Phase == SessionPhase.Playing && World.FindPlayer(command.PlayerId) != null) Commands.Enqueue(command);
    }

    public void Undo(int playerId)
    {
        if (Phase == SessionPhase.Playing) Commands.UndoLast(World, playerId);
    }

    public void Tick(double dt)
    {
        if (Phase == SessionPhase.Playing)
        {
            TickPlaying(dt);
        }
        else if (Phase == SessionPhase.LevelComplete)
        {
            _wait -= dt;
            if (_wait <= 0) LoadLevel(World.Level.Index + 1);
        }
    }

    private void TickPlaying(double dt)
    {
        foreach (var player in _players)
        {
            player.Powers.Update(dt);
            // unused time of the last tick is kept, so the speed is exact
            player.MoveCooldown = Math.Max(player.MoveCooldown - dt, -dt);
            if (player.MoveCooldown <= 0) QueueStep(player);
        }
        Commands.ExecutePending(this);

        CollectItems();
        CheckContacts();
        foreach (var zombie in World.Zombies) zombie.Update(World, dt);
        CheckContacts();
        UpdateDoor();

        if (_players.Any(p => p.Health <= 0))
            EndLevel(SessionPhase.Defeat);
        else if (_players.All(p => World.ExitTiles.Contains(p.Position)))
            EndLevel(World.Level.Index == MaxLevel ? SessionPhase.Victory : SessionPhase.LevelComplete);
    }

    private void QueueStep(Player player)
    {
        if (player.Held == Direction.None) return;
        Commands.Enqueue(new SetDirectionCommand(player.Id, player.Held));
        Commands.Enqueue(new StartStepCommand(player.Id));
    }

    private void CollectItems()
    {
        foreach (var player in _players)
        {
            var item = World.Items.Find(i => i.Position == player.Position);
            if (item == null) continue;
            item.Apply(player);
            World.Items.Remove(item);
            Events.Publish(new GameEvent("ItemCollected", player.Id));
        }
    }

    private void CheckContacts()
    {
        foreach (var zombie in World.Zombies)
        {
            var victim = _players.Find(p => p.Position == zombie.Position);
            if (victim != null) zombie.OnContact(victim, Events);
        }
    }

    // the door opens when players stand on all levers, then it stays open
    private void UpdateDoor()
    {
        foreach (var lever in World.Levers)
            lever.IsActive = _players.Any(p => p.Position == lever.Position);

        if (World.DoorOpen || !World.Levers.All(l => l.IsActive)) return;
        World.DoorOpen = true;
        Events.Publish(new GameEvent("DoorOpened", 0));
    }

    private void EndLevel(SessionPhase phase)
    {
        Phase = phase;
        _wait = Settings.MessageSeconds;
        Events.Publish(new GameEvent(phase.ToString(), 0));
    }
}
