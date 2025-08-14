using GameServer.Models;

namespace GameServer.Interfaces
{
    public interface IGameStateService
    {
        Task<PlayerInfo> GetPlayerInfoAsync(string name);
        Task AddPlayerAsync(PlayerInfo player);
        Task UpdatePlayerAsync(string name, int x, int y);
        Task<IEnumerable<PlayerInfo>> GetAllPlayersAsync();
        Task RemovePlayerAsync(string name);
        Task RemoveInactivePlayersAsync(TimeSpan timeout);
        Task<string> SerializeAllPlayersAsync();
    }
}
