using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TradeSystem.Interfaces;
using TradeSystem.Models.Messages;
using TradeSystem.Models;
namespace TradeSystem.Services
{
    public class WebSocketClient : IWebSocketClient
    {
        private ClientWebSocket? _socket;
        private readonly ILogger _logger;
        private readonly IMessageHandler _messageHandler;
        private CancellationTokenSource? _cancellationTokenSource;
        private readonly object _lockObject = new();

        public string? Username { get; private set; }
        public string? ConnectionId { get; private set; }
        public IReadOnlyDictionary<string, PlayerInfo> ConnectedPlayers => _connectedPlayers;
        private readonly Dictionary<string, PlayerInfo> _connectedPlayers = new();

        public bool IsConnected => _socket?.State == WebSocketState.Open;

        // Eventos de conexão
        public event Action<string>? OnConnectionEstablished;
        public event Action<string>? OnLoginSuccess;
        public event Action<string>? OnConnectionLost;

        // Eventos de jogadores
        public event Action<PlayerInfo>? OnNewPlayer;
        public event Action<List<PlayerInfo>>? OnPlayersUpdated;

        // Eventos de trade
        public event Action<string>? OnTradeInviteReceived;
        public event Action<string>? OnTradeAccepted;
        public event Action<int, string[]>? OnTradeStarted;
        public event Action<int, List<Item>, int>? OnTradeOfferUpdate;
        public event Action<int, string>? OnTradeOfferAccept;
        public event Action<int>? OnTradeCancel;
        public event Action<int>? OnTradeCommit;
        public event Action<int, string, string>? OnTradeError;

        public WebSocketClient(ILogger logger, IMessageHandler messageHandler)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _messageHandler = messageHandler ?? throw new ArgumentNullException(nameof(messageHandler));
            
            RegisterMessageHandlers();
        }

        private void RegisterMessageHandlers()
        {
            _messageHandler.RegisterHandler<ConnectionMessage>("connection", HandleConnectionMessage);
            _messageHandler.RegisterHandler<LoginOkMessage>("login_ok", HandleLoginOkMessage);
            _messageHandler.RegisterHandler<PlayersListMessage>("players_list", HandlePlayersListMessage);
            _messageHandler.RegisterHandler<NewPlayerMessage>("new_player", HandleNewPlayerMessage);
            _messageHandler.RegisterHandler<TradeInviteMessage>("trade_invite", HandleTradeInviteMessage);
            _messageHandler.RegisterHandler<TradeAcceptMessage>("trade_accept", HandleTradeAcceptMessage);
            _messageHandler.RegisterHandler<TradeStartedMessage>("trade_started", HandleTradeStartedMessage);
            _messageHandler.RegisterHandler<TradeOfferUpdateMessage>("trade_offer_update", HandleTradeOfferUpdateMessage);
            _messageHandler.RegisterHandler<TradeOfferAcceptMessage>("trade_offer_accept", HandleTradeOfferAcceptMessage);
            _messageHandler.RegisterHandler<TradeCancelMessage>("trade_cancel", HandleTradeCancelMessage);
            _messageHandler.RegisterHandler<TradeCommitMessage>("trade_commit", HandleTradeCommitMessage);
            _messageHandler.RegisterHandler<TradeErrorMessage>("trade_error", HandleTradeErrorMessage);
            _messageHandler.RegisterHandler<SnapshotMessage>("snapshot", HandleSnapshotMessage);
        }

        public async Task ConnectAsync(string uri)
        {
            if (IsConnected)
            {
                _logger.LogWarning("Already connected to WebSocket");
                return;
            }

            try
            {
                _socket = new ClientWebSocket();
                _cancellationTokenSource = new CancellationTokenSource();
                
                await _socket.ConnectAsync(new Uri(uri), _cancellationTokenSource.Token);
                _logger.LogInfo($"Connected to WebSocket: {uri}");

                _ = Task.Run(ReceiveLoop, _cancellationTokenSource.Token);
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to connect to WebSocket", ex);
                throw;
            }
        }

        public async Task DisconnectAsync()
        {
            if (!IsConnected) return;

            try
            {
                _cancellationTokenSource?.Cancel();
                
                if (_socket?.State == WebSocketState.Open)
                {
                    await _socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client disconnecting", CancellationToken.None);
                }
                
                _socket?.Dispose();
                _socket = null;
                
                ConnectionId = null;
                Username = null;
                _connectedPlayers.Clear();
                
                _logger.LogInfo("Disconnected from WebSocket");
            }
            catch (Exception ex)
            {
                _logger.LogError("Error during WebSocket disconnect", ex);
            }
        }

        public async Task SendAsync(string message)
        {
            if (!IsConnected)
            {
                _logger.LogWarning("Cannot send message: WebSocket not connected");
                return;
            }

            try
            {
                var buffer = Encoding.UTF8.GetBytes(message);
                await _socket!.SendAsync(
                    new ArraySegment<byte>(buffer),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None
                );
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to send WebSocket message", ex);
                throw;
            }
        }

        private async Task ReceiveLoop()
        {
            var buffer = new byte[4096];

            try
            {
                while (_socket?.State == WebSocketState.Open && !_cancellationTokenSource!.Token.IsCancellationRequested)
                {
                    var result = await _socket.ReceiveAsync(
                        new ArraySegment<byte>(buffer), 
                        _cancellationTokenSource.Token
                    );

                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        _logger.LogInfo("WebSocket closed by server");
                        OnConnectionLost?.Invoke("Server closed connection");
                        break;
                    }

                    var message = Encoding.UTF8.GetString(buffer, 0, result.Count);

                    await _messageHandler.HandleMessageAsync(message);
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInfo("WebSocket receive loop cancelled");
            }
            catch (Exception ex)
            {
                _logger.LogError("Error in WebSocket receive loop", ex);
                OnConnectionLost?.Invoke($"Connection error: {ex.Message}");
            }
        }

        // Message handlers
        private async Task HandleConnectionMessage(ConnectionMessage message)
        {
            ConnectionId = message.Id;
            _logger.LogInfo($"Connection established with ID: {ConnectionId}");
            OnConnectionEstablished?.Invoke(ConnectionId);
        }

        private async Task HandleLoginOkMessage(LoginOkMessage message)
        {
            Username = message.Username;
            _logger.LogInfo($"Login successful for user: {Username}");
            OnLoginSuccess?.Invoke(message.Id);
        }

        private async Task HandlePlayersListMessage(PlayersListMessage message)
        {
            lock (_lockObject)
            {
                _connectedPlayers.Clear();
                foreach (var player in message.Players)
                {
                    _connectedPlayers[player.Name] = player;
                }
            }
            
            OnPlayersUpdated?.Invoke(new List<PlayerInfo>(message.Players));
        }

        private async Task HandleNewPlayerMessage(NewPlayerMessage message)
        {
            lock (_lockObject)
            {
                _connectedPlayers[message.Player.Name] = message.Player;
            }
            
            OnNewPlayer?.Invoke(message.Player);
        }

        private async Task HandleTradeInviteMessage(TradeInviteMessage message)
        {
            OnTradeInviteReceived?.Invoke(message.From);
        }

        private async Task HandleTradeAcceptMessage(TradeAcceptMessage message)
        {
            OnTradeAccepted?.Invoke(message.From);
        }

        private async Task HandleTradeStartedMessage(TradeStartedMessage message)
        {
            OnTradeStarted?.Invoke(message.TradeId, message.Players);
        }

        private async Task HandleTradeOfferUpdateMessage(TradeOfferUpdateMessage message)
        {
            OnTradeOfferUpdate?.Invoke(message.TradeId, new List<Item>(message.Items), message.Gold);
        }

        private async Task HandleTradeOfferAcceptMessage(TradeOfferAcceptMessage message)
        {
            OnTradeOfferAccept?.Invoke(message.TradeId, message.Player);
        }

        private async Task HandleTradeCancelMessage(TradeCancelMessage message)
        {
            OnTradeCancel?.Invoke(message.TradeId);
        }

        private async Task HandleTradeCommitMessage(TradeCommitMessage message)
        {
            OnTradeCommit?.Invoke(message.TradeId);
        }

        private async Task HandleTradeErrorMessage(TradeErrorMessage message)
        {
            _logger.LogError($"Trade error received - TradeId: {message.TradeId}, Error: {message.Error}, Message: {message.Message}");
            OnTradeError?.Invoke(message.TradeId, message.Error, message.Message);
        }

        private async Task HandleSnapshotMessage(SnapshotMessage message)
        {
            lock (_lockObject)
            {
                foreach (var player in message.Players)
                {
                    _connectedPlayers[player.Name] = player;
                }
            }
            
            OnPlayersUpdated?.Invoke(new List<PlayerInfo>(message.Players));
        }

        // Public methods for sending specific messages
        public async Task SendLoginAsync(string username)
        {
            var message = new LoginRequest { Username = username };
            await SendAsync(JsonSerializer.Serialize(message));
        }

        public async Task SendTradeRequestAsync(string targetPlayer)
        {
            if (string.IsNullOrEmpty(Username))
            {
                _logger.LogWarning("Cannot send trade request: not logged in");
                return;
            }

            var message = new TradeRequestMessage { From = Username, To = targetPlayer };
            await SendAsync(JsonSerializer.Serialize(message));
        }

        public async Task SendTradeAcceptAsync(string fromPlayer)
        {
            if (string.IsNullOrEmpty(Username))
            {
                _logger.LogWarning("Cannot send trade accept: not logged in");
                return;
            }

            var message = new TradeAcceptRequest { From = fromPlayer, To = Username };
            await SendAsync(JsonSerializer.Serialize(message));
        }

        public async Task SendTradeOfferUpdateAsync(int tradeId, List<Item> items, int gold)
        {
            if (string.IsNullOrEmpty(Username))
            {
                _logger.LogWarning("Cannot send trade offer update: not logged in");
                return;
            }

            var message = new TradeOfferUpdateRequest 
            { 
                TradeId = tradeId,
                Player = Username,
                Items = items.ToArray(), 
                Gold = gold 
            };
            await SendAsync(JsonSerializer.Serialize(message));
        }

        public async Task SendTradeCancelAsync(int tradeId)
        {
            var message = new TradeCancelRequest { TradeId = tradeId };
            await SendAsync(JsonSerializer.Serialize(message));
        }

        public async Task SendTradeOfferAcceptAsync(int tradeId, string player)
        {
            var message = new TradeOfferAcceptRequest { TradeId = tradeId, Player = player };
            await SendAsync(JsonSerializer.Serialize(message));
        }

        public async Task SendTradeCommitAsync(int tradeId)
        {
            var message = new TradeCommitRequest { TradeId = tradeId };
            await SendAsync(JsonSerializer.Serialize(message));
        }

        public async Task SendPlayerMovementAsync(string username, int x, int y)
        {
            var message = new MoveRequest { Username = username, X = x, Y = y };
            await SendAsync(JsonSerializer.Serialize(message));
        }
    }
}
