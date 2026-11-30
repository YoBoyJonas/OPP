namespace CastleEscape;

public class DirectionRequest
{
    public int PlayerId { get; set; }
    public string Direction { get; set; }
}

// HTTP version of the game, answers in JSON or XML
public static class GameplayEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/api/characters", (GameFacade game) => game.Characters());

        app.MapPost("/api/session", (GameFacade game, string preset) => Try(() =>
        {
            game.NewGame(preset);
            return Results.Ok(game.SessionId);
        }));

        app.MapPost("/api/session/join", (GameFacade game, string name, string character) =>
            Try(() => Results.Ok(game.Join(name, character))));

        app.MapPost("/api/session/direction", async (GameFacade game, HttpRequest request) =>
        {
            string body = await new StreamReader(request.Body).ReadToEndAsync();
            return Try(() =>
            {
                var serializer = MessageSerializers.Choose(null, request.ContentType);
                var data = serializer.Deserialize<DirectionRequest>(body);
                game.SubmitDirection(data.PlayerId, Enum.Parse<Direction>(data.Direction, true));
                return Results.Ok();
            });
        });

        app.MapGet("/api/session/state", (GameFacade game, HttpRequest request, string format) =>
        {
            var serializer = MessageSerializers.Choose(format, request.Headers.Accept);
            return Results.Text(serializer.Serialize(game.GetState()), serializer.ContentType);
        });

        app.MapGet("/api/session/poll", (GameFacade game, PollingBufferChannel channel, int after) =>
            channel.Read(game.SessionId, after));
    }

    private static IResult Try(Func<IResult> action)
    {
        try
        {
            return action();
        }
        catch (Exception ex)
        {
            return Results.BadRequest(ex.Message);
        }
    }
}
