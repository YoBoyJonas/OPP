namespace CastleEscape;

// COMMAND
public interface IGameCommand
{
    int PlayerId { get; }
    bool Execute(GameWorld world); // false = nothing happened, so there is nothing to undo
    void Undo(GameWorld world);
}

public class SetDirectionCommand : IGameCommand
{
    private readonly Direction _direction;
    private Direction _old;

    public int PlayerId { get; }

    public SetDirectionCommand(int playerId, Direction direction)
    {
        PlayerId = playerId;
        _direction = direction;
    }

    public bool Execute(GameWorld world)
    {
        var player = world.FindPlayer(PlayerId);
        if (player == null || player.Facing == _direction) return false;
        _old = player.Facing;
        player.Facing = _direction;
        return true;
    }

    public void Undo(GameWorld world)
    {
        var player = world.FindPlayer(PlayerId);
        if (player != null) player.Facing = _old;
    }
}

public class StartStepCommand : IGameCommand
{
    private GridPos _old;

    public int PlayerId { get; }

    public StartStepCommand(int playerId)
    {
        PlayerId = playerId;
    }

    public bool Execute(GameWorld world)
    {
        var player = world.FindPlayer(PlayerId);
        if (player == null || player.MoveCooldown > 0) return false;

        var target = player.Position.Move(player.Facing);
        if (!world.CanPlayerEnter(player, target)) return false;

        _old = player.Position;
        player.Position = target;
        player.MoveCooldown += 1 / player.Powers.Abilities.SpeedOn(world.ObstacleAt(target));
        return true;
    }

    public void Undo(GameWorld world)
    {
        var player = world.FindPlayer(PlayerId);
        bool taken = world.Players.Any(p => p != player && p.Position == _old);
        if (player != null && !taken) player.Position = _old;
    }
}

public class GivePowerCommand : IGameCommand
{
    private readonly PowerGrant _grant;
    private List<ActivePower> _old;

    public int PlayerId { get; }

    public GivePowerCommand(int playerId, PowerGrant grant)
    {
        PlayerId = playerId;
        _grant = grant;
    }

    public bool Execute(GameWorld world)
    {
        var player = world.FindPlayer(PlayerId);
        if (player == null) return false;
        _old = player.Powers.Save();
        player.Powers.Gain(_grant);
        return true;
    }

    public void Undo(GameWorld world)
    {
        var player = world.FindPlayer(PlayerId);
        if (player != null) player.Powers.Load(_old);
    }
}

public class RestartLevelCommand : IGameCommand
{
    private readonly GameSession _session;
    private readonly List<Action> _restorePlayers = new();
    private GameWorld _old;

    public int PlayerId { get; }

    public RestartLevelCommand(int playerId, GameSession session)
    {
        PlayerId = playerId;
        _session = session;
    }

    public bool Execute(GameWorld world)
    {
        _old = world;
        foreach (var player in world.Players)
        {
            var position = player.Position;
            int health = player.Health;
            int score = player.Score;
            var powers = player.Powers.Save();
            _restorePlayers.Add(() =>
            {
                player.Position = position;
                player.Health = health;
                player.Score = score;
                player.Powers.Load(powers);
            });
        }
        _session.RestartLevel(PlayerId);
        return true;
    }

    // goes back to the old world, players get their old values
    public void Undo(GameWorld world)
    {
        _session.World = _old;
        foreach (var restore in _restorePlayers) restore();
    }
}

public class SetZombieStrategyCommand : IGameCommand
{
    private readonly IZombieMovementStrategy _strategy;
    private readonly Dictionary<Zombie, IZombieMovementStrategy> _old = new();

    public int PlayerId { get; }

    public SetZombieStrategyCommand(int playerId, IZombieMovementStrategy strategy)
    {
        PlayerId = playerId;
        _strategy = strategy;
    }

    public bool Execute(GameWorld world)
    {
        foreach (var zombie in world.Zombies)
        {
            _old[zombie] = zombie.Strategy;
            zombie.Strategy = _strategy;
        }
        return true;
    }

    public void Undo(GameWorld world)
    {
        foreach (var pair in _old) pair.Key.Strategy = pair.Value;
    }
}

public class CommandProcessor
{
    private readonly Queue<IGameCommand> _pending = new();
    private readonly List<IGameCommand> _history = new();

    public void Enqueue(IGameCommand command) => _pending.Enqueue(command);

    public void ExecutePending(GameSession session)
    {
        // session.World is read every time, because a restart command replaces it
        while (_pending.Count > 0) Execute(_pending.Dequeue(), session.World);
    }

    public void Execute(IGameCommand command, GameWorld world)
    {
        if (!command.Execute(world)) return;
        _history.Add(command);
        if (_history.Count > 100) _history.RemoveAt(0);
    }

    public void UndoLast(GameWorld world, int playerId)
    {
        int index = _history.FindLastIndex(c => c.PlayerId == playerId);
        if (index < 0) return;
        _history[index].Undo(world);
        _history.RemoveAt(index);
    }

    public List<string> History() => _history.Select(c => $"{c.PlayerId}: {c.GetType().Name}").ToList();

    public void Clear()
    {
        _pending.Clear();
        _history.Clear();
    }
}
