using Microsoft.AspNetCore.SignalR;

namespace CastleEscape;

// BRIDGE: notifiers (what to send) are separate from channels (how to send)
public interface IClientChannel
{
    string Name { get; }
    Task SendAsync(string sessionId, string method, object message);
}

public class SignalRClientChannel : IClientChannel
{
    private readonly IHubContext<GameHub> _hub;

    public SignalRClientChannel(IHubContext<GameHub> hub)
    {
        _hub = hub;
    }

    public string Name => "SignalR";

    public Task SendAsync(string sessionId, string method, object message)
    {
        return _hub.Clients.Group(sessionId).SendAsync(method, message);
    }
}

public class PolledMessage
{
    public int Seq { get; set; }
    public string SessionId { get; set; }
    public string Method { get; set; }
    public string Body { get; set; }
}

// keeps messages until a client asks for them
public class PollingBufferChannel : IClientChannel
{
    private readonly List<PolledMessage> _messages = new();
    private int _seq;

    public string Name => "Polling";

    public Task SendAsync(string sessionId, string method, object message)
    {
        string body = System.Text.Json.JsonSerializer.Serialize(message, ContentLoader.JsonOptions);
        lock (_messages)
        {
            _messages.Add(new PolledMessage { Seq = ++_seq, SessionId = sessionId, Method = method, Body = body });
            if (_messages.Count > 100) _messages.RemoveAt(0);
        }
        return Task.CompletedTask;
    }

    public List<PolledMessage> Read(string sessionId, int afterSeq)
    {
        lock (_messages)
        {
            return _messages.Where(m => m.SessionId == sessionId && m.Seq > afterSeq).ToList();
        }
    }
}

public abstract class ClientNotifier
{
    public IClientChannel Channel { get; }
    protected abstract string Method { get; }

    protected ClientNotifier(IClientChannel channel)
    {
        Channel = channel;
    }

    public Task Notify(string sessionId, object message)
    {
        if (!ShouldSend(Method, message)) return Task.CompletedTask;
        return Channel.SendAsync(sessionId, Method, message);
    }

    protected virtual bool ShouldSend(string method, object message) => true;
}

public class StateNotifier : ClientNotifier
{
    private int _ticks;

    public int EveryNthTick { get; }
    protected override string Method => "state";

    public StateNotifier(IClientChannel channel, int everyNthTick) : base(channel)
    {
        EveryNthTick = everyNthTick;
    }

    protected override bool ShouldSend(string method, object message)
    {
        _ticks++;
        return _ticks % EveryNthTick == 0;
    }
}

public class EventNotifier : ClientNotifier
{
    protected override string Method => "event";

    public EventNotifier(IClientChannel channel) : base(channel) { }
}
