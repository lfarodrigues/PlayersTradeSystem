using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TradeSystem.Models;

namespace TradeSystem.Interfaces
{
    public interface IGameStateManager
    {
        // Propriedades do estado atual
        User? CurrentUser { get; }
        IReadOnlyDictionary<string, PlayerInfo> ConnectedPlayers { get; }
        
        // Eventos de estado
        event Action<User>? OnUserLogin;
        event Action? OnUserLogout;
        event Action<PlayerInfo>? OnPlayerJoined;
        event Action<string>? OnPlayerLeft;
        event Action<List<PlayerInfo>>? OnPlayersUpdated;
        
        // Métodos de gerenciamento de usuário
        Task LoginAsync(string username);
        Task LogoutAsync();
        
        // Métodos de gerenciamento de jogadores
        void AddPlayer(PlayerInfo player);
        void RemovePlayer(string playerName);
        void UpdatePlayers(List<PlayerInfo> players);
        PlayerInfo? GetPlayer(string playerName);
        
        // Métodos de movimentação
        Task SendPlayerMovementAsync(int x, int y);
    }
}
