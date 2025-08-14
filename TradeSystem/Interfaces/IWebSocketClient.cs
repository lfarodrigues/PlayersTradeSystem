using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TradeSystem.Models;

namespace TradeSystem.Interfaces
{
    public interface IWebSocketClient
    {
        string? Username { get; }
        string? ConnectionId { get; }
        IReadOnlyDictionary<string, PlayerInfo> ConnectedPlayers { get; }
        
        // Eventos de conexão
        event Action<string>? OnConnectionEstablished;
        event Action<string>? OnLoginSuccess;
        event Action<string>? OnConnectionLost;
        
        // Eventos de jogadores
        event Action<PlayerInfo>? OnNewPlayer;
        event Action<List<PlayerInfo>>? OnPlayersUpdated;
        
        // Eventos de trade
        event Action<string>? OnTradeInviteReceived;
        event Action<string>? OnTradeAccepted;
        event Action<int, string[]>? OnTradeStarted;
        event Action<int, List<Item>, int>? OnTradeOfferUpdate;
        event Action<int, string>? OnTradeOfferAccept;
        event Action<int>? OnTradeCancel;
        event Action<int>? OnTradeCommit;
        event Action<int, string, string>? OnTradeError;
        
        // Métodos de conexão
        Task ConnectAsync(string uri);
        Task DisconnectAsync();
        bool IsConnected { get; }
        
        // Métodos de comunicação
        Task SendAsync(string message);
        Task SendLoginAsync(string username);
        Task SendTradeRequestAsync(string targetPlayer);
        Task SendTradeAcceptAsync(string fromPlayer);
        Task SendTradeOfferUpdateAsync(int tradeId, List<Item> items, int gold);
        Task SendTradeOfferAcceptAsync(int tradeId, string player);
        Task SendTradeCancelAsync(int tradeId);
        Task SendTradeCommitAsync(int tradeId);
        Task SendPlayerMovementAsync(string username, int x, int y);
    }
}
