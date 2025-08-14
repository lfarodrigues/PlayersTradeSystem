using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TradeSystem.Interfaces;
using TradeSystem.Models;

namespace TradeSystem.Controllers
{
    public class TradeController
    {
        private readonly ITradeService _tradeService;
        private readonly IWebSocketClient _webSocketClient;
        private readonly ILogger _logger;

        public bool IsTradeActive => _tradeService.IsTradeActive;
        public TradeSession? CurrentSession => _tradeService.CurrentSession;

        // Expose trade service events
        public event Action? OnTradeStarted
        {
            add => _tradeService.OnTradeStarted += value;
            remove => _tradeService.OnTradeStarted -= value;
        }

        public event Action? OnTradeCanceled
        {
            add => _tradeService.OnTradeCanceled += value;
            remove => _tradeService.OnTradeCanceled -= value;
        }

        public event Action? OnTradeCompleted
        {
            add => _tradeService.OnTradeCompleted += value;
            remove => _tradeService.OnTradeCompleted -= value;
        }

        public event Action<IReadOnlyList<Item>, int, IReadOnlyList<Item>, int>? OnOfferUpdated
        {
            add => _tradeService.OnOfferUpdated += value;
            remove => _tradeService.OnOfferUpdated -= value;
        }

        public event Action<int, string, string>? OnTradeError
        {
            add => _tradeService.OnTradeError += value;
            remove => _tradeService.OnTradeError -= value;
        }

        // Additional events
        public event Action<string>? OnTradeInviteReceived;
        public event Action<int, string[]>? OnTradeStartedFromServer;
        public event Action<int, string>? OnTradeOfferAccept;

        public TradeController(ITradeService tradeService, IWebSocketClient webSocketClient, ILogger logger)
        {
            _tradeService = tradeService ?? throw new ArgumentNullException(nameof(tradeService));
            _webSocketClient = webSocketClient ?? throw new ArgumentNullException(nameof(webSocketClient));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            RegisterWebSocketEvents();
        }

        private void RegisterWebSocketEvents()
        {
            _webSocketClient.OnTradeInviteReceived += HandleTradeInviteReceived;
            _webSocketClient.OnTradeStarted += HandleTradeStartedFromServer;
            _webSocketClient.OnTradeOfferAccept += HandleTradeOfferAccept;
            _webSocketClient.OnTradeCommit += (tradeId) => _tradeService.HandleTradeCommit(tradeId);
        }

        public async Task SendTradeRequestAsync(string targetPlayer)
        {
            if (string.IsNullOrEmpty(targetPlayer))
                throw new ArgumentException("Target player cannot be null or empty", nameof(targetPlayer));

            if (IsTradeActive)
                throw new InvalidOperationException("Cannot send trade request while another trade is active");

            try
            {
                await _webSocketClient.SendTradeRequestAsync(targetPlayer);
                _logger.LogInfo($"Trade request sent to {targetPlayer}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to send trade request to {targetPlayer}", ex);
                throw;
            }
        }

        public async Task AcceptTradeRequestAsync(string fromPlayer)
        {
            if (string.IsNullOrEmpty(fromPlayer))
                throw new ArgumentException("From player cannot be null or empty", nameof(fromPlayer));

            if (IsTradeActive)
                throw new InvalidOperationException("Cannot accept trade request while another trade is active");

            try
            {
                await _webSocketClient.SendTradeAcceptAsync(fromPlayer);
                _logger.LogInfo($"Trade request accepted from {fromPlayer}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to accept trade request from {fromPlayer}", ex);
                throw;
            }
        }

        public async Task StartTradeAsync(TradeSession session)
        {
            if (session == null)
                throw new ArgumentNullException(nameof(session));

            try
            {
                await _tradeService.StartTradeAsync(session);
                _logger.LogInfo($"Trade session started with ID: {session.TradeId}");
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to start trade session", ex);
                throw;
            }
        }

        public async Task UpdateMyOfferAsync(List<Item> offer, int gold)
        {
            if (!IsTradeActive)
                throw new InvalidOperationException("No active trade to update offer");

            if (offer == null)
                throw new ArgumentNullException(nameof(offer));

            if (gold < 0)
                throw new ArgumentException("Gold amount cannot be negative", nameof(gold));

            try
            {
                await _tradeService.UpdateMyOfferAsync(offer, gold);
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to update trade offer", ex);
                throw;
            }
        }

        public async Task CancelTradeAsync()
        {
            if (!IsTradeActive || CurrentSession == null)
                throw new InvalidOperationException("No active trade to cancel");

            try
            {
                await _tradeService.CancelTradeAsync(CurrentSession.User.PlayerInfo.Name);
                _logger.LogInfo("Trade canceled by local user");
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to cancel trade", ex);
                throw;
            }
        }

        public async Task CompleteTradeAsync()
        {
            if (!IsTradeActive)
                throw new InvalidOperationException("No active trade to complete");

            try
            {
                await _tradeService.CompleteTradeAsync();
                _logger.LogInfo("Trade completed successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to complete trade", ex);
                throw;
            }
        }

        // Event handlers
        private void HandleTradeInviteReceived(string fromPlayer)
        {
            _logger.LogInfo($"Trade invite received from {fromPlayer}");
            OnTradeInviteReceived?.Invoke(fromPlayer);
        }

        private void HandleTradeStartedFromServer(int tradeId, string[] players)
        {
            _logger.LogInfo($"Trade started from server with ID: {tradeId}, Players: {string.Join(", ", players)}");
            
            // TODO: Aqui precisaríamos obter as informações dos usuários para criar a sessão
            // Por enquanto, vamos apenas notificar o evento
            OnTradeStartedFromServer?.Invoke(tradeId, players);
        }

        private void HandleTradeOfferAccept(int tradeId, string player)
        {
            _logger.LogInfo($"Trade offer accept received - TradeId: {tradeId}, Player: {player}");
            OnTradeOfferAccept?.Invoke(tradeId, player);
        }

        // Método para criar uma sessão de trade manualmente (para testes ou quando necessário)
        public async Task CreateTradeSessionAsync(int tradeId, User currentUser, User partner)
        {
            if (currentUser == null)
                throw new ArgumentNullException(nameof(currentUser));
                
            if (partner == null)
                throw new ArgumentNullException(nameof(partner));

            var session = new TradeSession(tradeId, currentUser, partner);
            await _tradeService.StartTradeAsync(session);
            _logger.LogInfo($"Trade session created manually with ID: {tradeId}");
        }

        // Helper methods
        public bool CanStartTrade()
        {
            return !IsTradeActive && _webSocketClient.IsConnected;
        }

        public bool CanUpdateOffer()
        {
            return IsTradeActive && CurrentSession != null;
        }

        public bool CanCancelTrade()
        {
            return IsTradeActive && CurrentSession != null;
        }

        public bool CanCompleteTrade()
        {
            return IsTradeActive && CurrentSession != null;
        }

        public List<Item> GetMyOffer()
        {
            return CurrentSession?.MyOffer ?? new List<Item>();
        }

        public List<Item> GetPartnerOffer()
        {
            return CurrentSession?.PartnerOffer ?? new List<Item>();
        }

        public int GetMyGoldOffer()
        {
            return CurrentSession?.MyGoldOffer ?? 0;
        }

        public int GetPartnerGoldOffer()
        {
            return CurrentSession?.PartnerGoldOffer ?? 0;
        }

        public User? GetCurrentUser()
        {
            return CurrentSession?.User;
        }

        public User? GetPartner()
        {
            return CurrentSession?.Partner;
        }

        public async Task SendTradeOfferAcceptAsync(int tradeId, string player)
        {
            try
            {
                await _webSocketClient.SendTradeOfferAcceptAsync(tradeId, player);
                _logger.LogInfo($"Trade offer accept sent for trade {tradeId} by player {player}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to send trade offer accept for trade {tradeId}", ex);
                throw;
            }
        }
    }
}
