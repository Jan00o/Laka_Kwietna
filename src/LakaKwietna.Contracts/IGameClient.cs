using System.Threading.Tasks;
using LakaKwietna.Contracts.Dto;

namespace LakaKwietna.Contracts
{
    public interface IGameClient
    {
        Task LobbyUpdated(LobbyStateDto lobby);

        Task GameStarted(GameSnapshotDto snapshot);

        Task ShopFieldSwapped(ShopFieldSwappedEventDto swapped);

        Task TurnCompleted(TurnCompletedEventDto completed);

        Task TurnPreviewShared(TurnPreviewDto preview);

        Task PlayerConnectionChanged(PlayerConnectionChangedEventDto change);

        Task GameFinished(GameResultDto result);
    }
}
