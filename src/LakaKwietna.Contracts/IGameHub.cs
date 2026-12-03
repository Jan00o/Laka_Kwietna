using System.Threading.Tasks;
using LakaKwietna.Contracts.Dto;

namespace LakaKwietna.Contracts
{
    public interface IGameHub
    {
        Task<JoinResultDto> CreateGame(CreateGameRequest request);

        Task<JoinResultDto> JoinGame(JoinGameRequest request);

        Task<ReconnectResultDto> Reconnect(ReconnectRequest request);

        Task<ActionResultDto> LeaveGame();

        Task<ActionResultDto> StartGame();

        Task<ActionResultDto> SwapShopField(SwapShopFieldRequest request);

        Task<ActionResultDto> SubmitTurn(TurnSubmissionDto turn);

        Task ShareTurnPreview(TurnPreviewDto preview);

        Task<GameSnapshotDto> GetSnapshot();
    }
}
