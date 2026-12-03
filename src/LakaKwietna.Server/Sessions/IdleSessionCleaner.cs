using Microsoft.Extensions.Options;

namespace LakaKwietna.Server.Sessions;

public sealed class IdleSessionCleaner(SessionManager sessions, IOptions<GameSessionOptions> options, TimeProvider time) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.CleanupInterval, time);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                sessions.RemoveIdle();
            }
        }
        catch (OperationCanceledException)
        {
            // Serwer się zamyka.
        }
    }
}
