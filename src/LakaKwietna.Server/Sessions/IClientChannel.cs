using LakaKwietna.Contracts;
using LakaKwietna.Server.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace LakaKwietna.Server.Sessions;

public interface IClientChannel
{
    IGameClient Client(string connectionId);
}

public sealed class HubClientChannel(IHubContext<GameHub, IGameClient> hub) : IClientChannel
{
    public IGameClient Client(string connectionId) => hub.Clients.Client(connectionId);
}
