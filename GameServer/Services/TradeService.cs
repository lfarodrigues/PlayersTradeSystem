using GameServer.Interfaces;
using GameServer.Models;
using System.Collections.Concurrent;

namespace GameServer.Services
{
    public class TradeService : ITradeService
    {
        private readonly ConcurrentDictionary<int, Trade> _activeTrades = new();
        private readonly Interfaces.ILogger _logger;

        public TradeService(Interfaces.ILogger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<Trade> CreateTradeAsync(string initiator, string partner)
        {
            if (string.IsNullOrEmpty(initiator))
                throw new ArgumentException("Initiator cannot be null or empty", nameof(initiator));

            if (string.IsNullOrEmpty(partner))
                throw new ArgumentException("Partner cannot be null or empty", nameof(partner));

            if (string.Equals(initiator, partner, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Initiator and partner cannot be the same");

            // Check if either player is already in a trade
            var existingTrade = await GetTradeByPlayerAsync(initiator);
            if (existingTrade != null)
                throw new InvalidOperationException($"Player {initiator} is already in a trade");

            existingTrade = await GetTradeByPlayerAsync(partner);
            if (existingTrade != null)
                throw new InvalidOperationException($"Player {partner} is already in a trade");

            var trade = new Trade(initiator, partner);
            
            if (_activeTrades.TryAdd(trade.TradeId, trade))
            {
                _logger.LogInfo($"Trade created between {initiator} and {partner} (ID: {trade.TradeId})");
                return await Task.FromResult(trade);
            }

            throw new InvalidOperationException("Failed to create trade");
        }

        public async Task<Trade?> GetTradeByIdAsync(int tradeId)
        {
            var trade = _activeTrades.TryGetValue(tradeId, out var foundTrade) ? foundTrade : null;
            
            if (trade != null)
            {
                _logger.LogDebug($"Trade found by ID: {tradeId}");
            }

            return await Task.FromResult(trade);
        }

        public async Task<bool> CancelTradeAsync(int tradeId)
        {
            if (_activeTrades.TryRemove(tradeId, out var trade))
            {
                trade.Status = TradeStatus.Cancelled;
                _logger.LogInfo($"Trade {tradeId} cancelled between {trade.Initiator} and {trade.Partner}");
                return await Task.FromResult(true);
            }

            _logger.LogWarning($"Failed to cancel trade: Trade {tradeId} not found");
            return await Task.FromResult(false);
        }

        public async Task CompleteTrade(int tradeId)
        {
            if (_activeTrades.TryRemove(tradeId, out var trade))
            {
                trade.Status = TradeStatus.Completed;
                _logger.LogInfo($"Trade {tradeId} completed between {trade.Initiator} and {trade.Partner}");
            }
            else
            {
                _logger.LogWarning($"Failed to complete trade: Trade {tradeId} not found");
            }

            await Task.CompletedTask;
        }

        public async Task<IEnumerable<Trade>> GetActiveTradesAsync()
        {
            var activeTrades = _activeTrades.Values
                .Where(t => t.Status == TradeStatus.Active)
                .ToList();
            
            return await Task.FromResult(activeTrades);
        }

        public async Task<Trade?> GetTradeByPlayerAsync(string playerName)
        {
            if (string.IsNullOrEmpty(playerName))
                return null;

            var trade = _activeTrades.Values.FirstOrDefault(t => 
                t.Status == TradeStatus.Active && 
                (string.Equals(t.Initiator, playerName, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(t.Partner, playerName, StringComparison.OrdinalIgnoreCase)));

            if (trade != null)
            {
                _logger.LogDebug($"Found active trade for player: {playerName} (Trade ID: {trade.TradeId})");
            }

            return await Task.FromResult(trade);
        }

        public int GetActiveTradeCount()
        {
            return _activeTrades.Values.Count(t => t.Status == TradeStatus.Active);
        }

        public async Task<bool> IsPlayerInTradeAsync(string playerName)
        {
            var trade = await GetTradeByPlayerAsync(playerName);
            return trade != null;
        }
    }
}
