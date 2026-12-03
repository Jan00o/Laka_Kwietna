using System.Security.Cryptography;
using System.Text;

namespace LakaKwietna.Server.Sessions;

public sealed class SessionPlayer(string playerId, string name, string token)
{
    public string PlayerId { get; } = playerId;

    public string Name { get; } = name;

    public string Token { get; } = token;

    public string? ConnectionId { get; set; }

    public bool IsConnected => ConnectionId is not null;

    public bool HasToken(string? token) =>
        token is not null
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Token), Encoding.UTF8.GetBytes(token));

    public static string NewToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
