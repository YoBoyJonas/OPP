using Microsoft.AspNetCore.SignalR;

namespace CastleEscape;

public class GameHub : Hub
{
    private readonly GameFacade _game;

    public GameHub(GameFacade game)
    {
        _game = game;
    }

    public async Task<int> JoinGame(string name, string characterId)
    {
        if (PlayerId != 0) return PlayerId;
        try
        {
            PlayerId = _game.Join(name, characterId, Context.ConnectionId);
        }
        catch (InvalidOperationException ex)
        {
            throw new HubException(ex.Message); // game is full or unknown character
        }
        await Groups.AddToGroupAsync(Context.ConnectionId, _game.SessionId);
        return PlayerId;
    }

    // the key the player holds now, None when it is released
    public void SetDirection(string direction) => _game.SubmitDirection(PlayerId, Enum.Parse<Direction>(direction, true));

    public void Undo() => _game.Undo(PlayerId);

    public void Restart() => _game.Restart(PlayerId);

    public void GivePower(string power) => _game.GivePower(PlayerId, power);

    public void SetZombieStrategy(string strategy) => _game.SetZombieStrategy(PlayerId, strategy);

    public void SetCloneMode(string mode) => _game.SetCloneMode(Enum.Parse<CloneMode>(mode, true));

    public override Task OnDisconnectedAsync(Exception exception)
    {
        _game.Leave(Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }

    private int PlayerId
    {
        get => Context.Items.TryGetValue("player", out var id) ? (int)id : 0;
        set => Context.Items["player"] = value;
    }
}
