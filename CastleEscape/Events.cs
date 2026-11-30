namespace CastleEscape;

public class GameEvent
{
    public string Type { get; set; }
    public int PlayerId { get; set; }

    public GameEvent() { }

    public GameEvent(string type, int playerId)
    {
        Type = type;
        PlayerId = playerId;
    }
}

// OBSERVER
public interface IGameEventObserver
{
    void OnEvent(GameEvent gameEvent);
}

public class GameEventPublisher
{
    private readonly List<IGameEventObserver> _observers = new();

    public void Attach(IGameEventObserver observer) => _observers.Add(observer);

    public void Detach(IGameEventObserver observer) => _observers.Remove(observer);

    public void Publish(GameEvent gameEvent)
    {
        foreach (var observer in _observers) observer.OnEvent(gameEvent);
    }
}

public class SessionStatisticsObserver : IGameEventObserver
{
    private readonly Dictionary<string, int> _counts = new();

    public void OnEvent(GameEvent gameEvent)
    {
        _counts[gameEvent.Type] = _counts.GetValueOrDefault(gameEvent.Type) + 1;
    }

    public string Summary() => string.Join(", ", _counts.Select(c => c.Key + ": " + c.Value));
}

public class ClientNotificationObserver : IGameEventObserver
{
    private readonly string _sessionId;
    private readonly List<ClientNotifier> _notifiers;

    public ClientNotificationObserver(string sessionId, List<ClientNotifier> notifiers)
    {
        _sessionId = sessionId;
        _notifiers = notifiers;
    }

    public void OnEvent(GameEvent gameEvent)
    {
        foreach (var notifier in _notifiers) _ = notifier.Notify(_sessionId, gameEvent);
    }
}
