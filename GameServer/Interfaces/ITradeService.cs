using GameServer.Models;

namespace GameServer.Interfaces
{
    public interface ITradeService
    {
        Task<Trade> CreateTradeAsync(string initiator, string partner);
        Task<Trade?> GetTradeByIdAsync(int tradeId);
        Task<bool> CancelTradeAsync(int tradeId);
        Task CompleteTrade(int tradeId);
        Task<IEnumerable<Trade>> GetActiveTradesAsync();
        Task<Trade?> GetTradeByPlayerAsync(string playerName);
    }
}
