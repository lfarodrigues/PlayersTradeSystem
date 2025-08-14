using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TradeSystem.Interfaces;
using TradeSystem.Models;
namespace TradeSystem.Services
{
    public class TradeService : ITradeService
    {
        private readonly IWebSocketClient _webSocketClient;
        private readonly ILogger _logger;

        public TradeSession? CurrentSession { get; private set; }
        public bool IsTradeActive { get; private set; }

        // Eventos de trade
        public event Action? OnTradeStarted;
        public event Action? OnTradeCanceled;
        public event Action? OnTradeCompleted;
        public event Action<IReadOnlyList<Item>, int, IReadOnlyList<Item>, int>? OnOfferUpdated;
        public event Action<int, string, string>? OnTradeError;

        public TradeService(IWebSocketClient webSocketClient, ILogger logger)
        {
            _webSocketClient = webSocketClient ?? throw new ArgumentNullException(nameof(webSocketClient));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            
            RegisterWebSocketEvents();
        }

        private void RegisterWebSocketEvents()
        {
            _webSocketClient.OnTradeOfferUpdate += HandlePartnerOfferUpdate;
            _webSocketClient.OnTradeOfferAccept += HandleTradeOfferAccept;
            _webSocketClient.OnTradeCancel += HandleTradeCancel;
            _webSocketClient.OnTradeCommit += HandleTradeCommit;
            _webSocketClient.OnTradeError += HandleTradeError;
        }

        public async Task StartTradeAsync(TradeSession session)
        {
            if (session == null)
                throw new ArgumentNullException(nameof(session));

            if (IsTradeActive)
            {
                _logger.LogWarning("Cannot start trade: another trade is already active");
                throw new InvalidOperationException("Another trade is already active");
            }

            CurrentSession = session;
            IsTradeActive = true;

            // Clear previous offers
            session.MyOffer.Clear();
            session.PartnerOffer.Clear();
            session.MyGoldOffer = 0;
            session.PartnerGoldOffer = 0;

            _logger.LogInfo($"Trade started with ID: {session.TradeId}");
            OnTradeStarted?.Invoke();
        }

        public async Task UpdateMyOfferAsync(List<Item> offer, int gold)
        {
            if (!IsTradeActive || CurrentSession == null)
            {
                _logger.LogWarning("Cannot update offer: no active trade");
                return;
            }

            if (offer == null)
                throw new ArgumentNullException(nameof(offer));

            if (gold < 0)
                throw new ArgumentException("Gold amount cannot be negative", nameof(gold));

            try
            {
                // Update local session
                CurrentSession.MyOffer.Clear();
                CurrentSession.MyOffer.AddRange(offer);
                CurrentSession.MyGoldOffer = gold;

                // Send update to server
                await _webSocketClient.SendTradeOfferUpdateAsync(CurrentSession.TradeId, offer, gold);
                
                // Notify listeners
                OnOfferUpdated?.Invoke(
                    CurrentSession.MyOffer.AsReadOnly(),
                    CurrentSession.MyGoldOffer,
                    CurrentSession.PartnerOffer.AsReadOnly(),
                    CurrentSession.PartnerGoldOffer
                );
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to update trade offer", ex);
                throw;
            }
        }

        public async Task CancelTradeAsync(string canceledBy)
        {
            if (!IsTradeActive || CurrentSession == null)
            {
                _logger.LogWarning("Cannot cancel trade: no active trade");
                return;
            }

            if (string.IsNullOrEmpty(canceledBy))
                throw new ArgumentException("CanceledBy cannot be null or empty", nameof(canceledBy));

            try
            {
                var isLocalCancel = canceledBy == CurrentSession.User.PlayerInfo.Name;

                // Return items to local user's inventory if they initiated the cancel
                if (isLocalCancel)
                {
                    CurrentSession.User.Inventory.AddRange(CurrentSession.MyOffer);
                    await _webSocketClient.SendTradeCancelAsync(CurrentSession.TradeId);
                }

                // Clear session
                CurrentSession.MyOffer.Clear();
                CurrentSession.MyGoldOffer = 0;
                CurrentSession.PartnerOffer.Clear();
                CurrentSession.PartnerGoldOffer = 0;

                IsTradeActive = false;
                var tradeId = CurrentSession.TradeId;
                CurrentSession = null;

                _logger.LogInfo($"Trade {tradeId} canceled by {canceledBy}");
                OnTradeCanceled?.Invoke();
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to cancel trade", ex);
                throw;
            }
        }

        public async Task CompleteTradeAsync()
        {
            if (!IsTradeActive || CurrentSession == null)
            {
                _logger.LogWarning("Cannot complete trade: no active trade");
                return;
            }

            try
            {
                // Perform the item exchange
                CurrentSession.Partner.Inventory.AddRange(CurrentSession.MyOffer);
                CurrentSession.User.Inventory.AddRange(CurrentSession.PartnerOffer);

                // Exchange gold
                CurrentSession.User.Gold -= CurrentSession.MyGoldOffer;
                CurrentSession.User.Gold += CurrentSession.PartnerGoldOffer;
                CurrentSession.Partner.Gold -= CurrentSession.PartnerGoldOffer;
                CurrentSession.Partner.Gold += CurrentSession.MyGoldOffer;

                // Send commit to server
                await _webSocketClient.SendTradeCommitAsync(CurrentSession.TradeId);

                // Clear session
                CurrentSession.MyOffer.Clear();
                CurrentSession.PartnerOffer.Clear();
                CurrentSession.MyGoldOffer = 0;
                CurrentSession.PartnerGoldOffer = 0;

                IsTradeActive = false;
                var tradeId = CurrentSession.TradeId;
                CurrentSession = null;

                _logger.LogInfo($"Trade {tradeId} completed successfully");
                OnTradeCompleted?.Invoke();
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to complete trade", ex);
                throw;
            }
        }

        public void HandlePartnerOfferUpdate(int tradeId, List<Item> items, int gold)
        {
            if (!IsTradeActive || CurrentSession == null)
            {
                _logger.LogWarning($"Received offer update for trade {tradeId} but no active trade");
                return;
            }

            if (tradeId != CurrentSession.TradeId)
            {
                _logger.LogWarning($"Received offer update for trade {tradeId} but current trade is {CurrentSession.TradeId}");
                return;
            }

            if (items == null)
            {
                _logger.LogWarning("Received null items in partner offer update");
                return;
            }

            if (gold < 0)
            {
                _logger.LogWarning($"Received negative gold amount in partner offer: {gold}");
                return;
            }

            // Update partner's offer
            CurrentSession.PartnerOffer.Clear();
            CurrentSession.PartnerOffer.AddRange(items);
            CurrentSession.PartnerGoldOffer = gold;

            // Notify listeners
            OnOfferUpdated?.Invoke(
                CurrentSession.MyOffer.AsReadOnly(),
                CurrentSession.MyGoldOffer,
                CurrentSession.PartnerOffer.AsReadOnly(),
                CurrentSession.PartnerGoldOffer
            );
        }

        public void HandleTradeCancel(int tradeId)
        {
            if (!IsTradeActive || CurrentSession == null)
            {
                _logger.LogWarning($"Received cancel for trade {tradeId} but no active trade");
                return;
            }

            if (tradeId != CurrentSession.TradeId)
            {
                _logger.LogWarning($"Received cancel for trade {tradeId} but current trade is {CurrentSession.TradeId}");
                return;
            }

            _logger.LogInfo($"Partner canceled trade {tradeId}");
            
            // Cancel without sending message to server (partner already canceled)
            _ = Task.Run(async () =>
            {
                try
                {
                    await CancelTradeAsync(CurrentSession.Partner.PlayerInfo.Name);
                }
                catch (Exception ex)
                {
                    _logger.LogError("Error handling partner trade cancel", ex);
                }
            });
        }

        public void HandleTradeOfferAccept(int tradeId, string player)
        {
            _logger.LogInfo($"Received trade offer accept - TradeId: {tradeId}, Player: {player}");
            
            // Notificar através do evento que alguém aceitou
            // A UI pode usar isso para atualizar os botões de interface
        }

        public void HandleTradeCommit(int tradeId)
        {
            if (!IsTradeActive || CurrentSession == null)
            {
                _logger.LogWarning($"Received commit for trade {tradeId} but no active trade");
                return;
            }

            if (tradeId != CurrentSession.TradeId)
            {
                _logger.LogWarning($"Received commit for trade {tradeId} but current trade is {CurrentSession.TradeId}");
                return;
            }

            _logger.LogInfo($"Processing trade commit for trade {tradeId}");
            
            try
            {
                // Adicionar itens do parceiro ao inventário do usuário
                CurrentSession.User.Inventory.AddRange(CurrentSession.PartnerOffer);
                
                // Adicionar gold do parceiro ao usuário e remover gold oferecido
                CurrentSession.User.Gold += CurrentSession.PartnerGoldOffer;
                CurrentSession.User.Gold -= CurrentSession.MyGoldOffer;

                // Clear session
                CurrentSession.MyOffer.Clear();
                CurrentSession.PartnerOffer.Clear();
                CurrentSession.MyGoldOffer = 0;
                CurrentSession.PartnerGoldOffer = 0;

                IsTradeActive = false;
                CurrentSession = null;

                _logger.LogInfo($"Trade {tradeId} committed successfully");
                OnTradeCompleted?.Invoke();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to handle trade commit for trade {tradeId}", ex);
            }
        }

        public void HandleTradeError(int tradeId, string error, string message)
        {
            _logger.LogError($"Trade error received - TradeId: {tradeId}, Error: {error}, Message: {message}");
            
            // Se há uma sessão ativa e corresponde ao ID do erro, cancelar o trade
            if (IsTradeActive && CurrentSession != null && CurrentSession.TradeId == tradeId)
            {
                CurrentSession = null;
                IsTradeActive = false;
                OnTradeCanceled?.Invoke();
            }
            
            // Propagar o evento
            OnTradeError?.Invoke(tradeId, error, message);
        }
    }
}
