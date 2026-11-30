namespace CastleEscape;

// calls the tick method 20 times a second
public class GameLoopService : BackgroundService
{
    public const double TickSeconds = 0.05;

    private readonly GameFacade _facade;

    public GameLoopService(GameFacade facade)
    {
        _facade = facade;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(TickSeconds));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                _facade.Tick(TickSeconds);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex); // one bad tick must not stop the server
            }
        }
    }
}
