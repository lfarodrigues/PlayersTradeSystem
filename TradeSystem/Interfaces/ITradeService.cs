using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TradeSystem.Models;

namespace TradeSystem.Interfaces
{
    public interface ITradeService
    {
        // Eventos de trade
        event Action? OnTradeStarted;
        event Action? OnTradeCanceled;
        event Action? OnTradeCompleted;
        event Action<IReadOnlyList<Item>, int, IReadOnlyList<Item>, int>? OnOfferUpdated;
        event Action<int, string, string>? OnTradeError;
        
        // Propriedades do trade ativo
        bool IsTradeActive { get; }
        TradeSession? CurrentSession { get; }
        
        // Métodos de controle de trade
        Task StartTradeAsync(TradeSession session);
        Task UpdateMyOfferAsync(List<Item> offer, int gold);
        Task CancelTradeAsync(string canceledBy);
        Task CompleteTradeAsync();
        
        // Métodos de recebimento de atualizações do servidor
        void HandlePartnerOfferUpdate(int tradeId, List<Item> items, int gold);
        void HandleTradeCancel(int tradeId);
        void HandleTradeCommit(int tradeId);
        void HandleTradeError(int tradeId, string error, string message);
    }
}
