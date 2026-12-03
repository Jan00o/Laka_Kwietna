namespace LakaKwietna.Server.Sessions;

public sealed class GameSessionOptions
{
    public const string Section = "Sessions";

    public int MaxSessions { get; set; } = 20;

    public TimeSpan IdleTimeout { get; set; } = TimeSpan.FromMinutes(15);

    public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromMinutes(1);

    public int MaxNameLength { get; set; } = 20;
}
