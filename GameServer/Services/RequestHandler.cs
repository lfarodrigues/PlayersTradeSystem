using GameServer.Handlers;
using GameServer.Interfaces;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace GameServer.Services
{
    public class RequestHandler : IWebSocketHandler
    {
        private readonly LoginHandler _loginHandler;
        private readonly TradeHandler _tradeHandler;
        private readonly IConnectionManager _connections;
        private readonly IGameStateService _gameStateService;
        private readonly IMessageHandler _messageHandler;
        private readonly Interfaces.ILogger _logger;
        private readonly Timer _snapshotTimer;

        public RequestHandler(
            LoginHandler loginHandler, 
            TradeHandler tradeHandler, 
            IConnectionManager connections,
            IGameStateService gameStateService,
            IMessageHandler messageHandler,
            Interfaces.ILogger logger)
        {
            _loginHandler = loginHandler ?? throw new ArgumentNullException(nameof(loginHandler));
            _tradeHandler = tradeHandler ?? throw new ArgumentNullException(nameof(tradeHandler));
            _connections = connections ?? throw new ArgumentNullException(nameof(connections));
            _gameStateService = gameStateService ?? throw new ArgumentNullException(nameof(gameStateService));
            _messageHandler = messageHandler ?? throw new ArgumentNullException(nameof(messageHandler));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            RegisterMessageHandlers();

            // Snapshots a cada 100ms
            _snapshotTimer = new Timer(async _ => await SendSnapshotsAsync(), null, 0, 100);
        }

        private void RegisterMessageHandlers()
        {
            _messageHandler.RegisterHandler("login", HandleLoginMessage);
            _messageHandler.RegisterHandler("move", HandleMoveMessage);
            _messageHandler.RegisterHandler("trade_request", HandleTradeRequestMessage);
            _messageHandler.RegisterHandler("trade_accept", HandleTradeAcceptMessage);
            _messageHandler.RegisterHandler("trade_offer_accept", HandleTradeOfferAcceptMessage);
            _messageHandler.RegisterHandler("trade_offer_update", HandleTradeOfferUpdateMessage);
            _messageHandler.RegisterHandler("trade_cancel", HandleTradeCancelMessage);
            _messageHandler.RegisterHandler("trade_commit", HandleTradeCommitMessage);
        }

        public async Task HandleConnectionAsync(WebSocket socket)
        {
            var connectionId = Guid.NewGuid().ToString();
            
            if (!_connections.AddClient(connectionId, socket))
            {
                _logger.LogError($"Failed to add client with connection ID: {connectionId}");
                await CloseSocketAsync(socket, "Failed to establish connection");
                return;
            }

            try
            {
                // Send connection confirmation
                await _connections.SendAsync(socket, new { type = "connection", id = connectionId });
                _logger.LogInfo($"WebSocket connection established: {connectionId}");

                var buffer = new byte[4096];
                
                while (socket.State == WebSocketState.Open)
                {
                    var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        _logger.LogInfo($"WebSocket close requested by client: {connectionId}");
                        break;
                    }

                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                        await _messageHandler.HandleMessageAsync(message, connectionId);
                    }
                }
            }
            catch (WebSocketException ex)
            {
                _logger.LogWarning($"WebSocket exception for connection {connectionId}: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Unexpected error handling connection {connectionId}", ex);
            }
            finally
            {
                _connections.RemoveClient(connectionId);
                _logger.LogInfo($"WebSocket connection closed: {connectionId}");
            }
        }

        // Message handler methods
        private async Task HandleLoginMessage(JsonElement json, string connectionId)
        {
            await _loginHandler.HandleAsync(json, connectionId);
        }

        private async Task HandleMoveMessage(JsonElement json, string connectionId)
        {
            if (json.TryGetProperty("x", out var xProp) &&
                json.TryGetProperty("y", out var yProp) &&
                json.TryGetProperty("username", out var userProp))
            {
                var username = userProp.GetString();
                var x = xProp.GetInt32();
                var y = yProp.GetInt32();

                if (!string.IsNullOrEmpty(username))
                {
                    await _gameStateService.UpdatePlayerAsync(username, x, y);
                }
            }
            else
            {
                _logger.LogWarning($"Invalid move message from connection {connectionId}");
            }
        }

        private async Task HandleTradeRequestMessage(JsonElement json, string connectionId)
        {
            await _tradeHandler.HandleTradeRequest(json);
        }

        private async Task HandleTradeAcceptMessage(JsonElement json, string connectionId)
        {
            await _tradeHandler.HandleTradeAccept(json);
        }

        private async Task HandleTradeOfferUpdateMessage(JsonElement json, string connectionId)
        {
            await _tradeHandler.HandleOfferUpdate(json);
        }

        private async Task HandleTradeCancelMessage(JsonElement json, string connectionId)
        {
            await _tradeHandler.HandleTradeCancel(json);
        }

        private async Task HandleTradeOfferAcceptMessage(JsonElement json, string connectionId)
        {
            await _tradeHandler.HandleTradeOfferAccept(json);
        }

        private async Task HandleTradeCommitMessage(JsonElement json, string connectionId)
        {
            await _tradeHandler.HandleTradeCommit(json);
        }

        public async Task SendSnapshotsAsync()
        {
            try
            {
                await _gameStateService.RemoveInactivePlayersAsync(TimeSpan.FromSeconds(3600));

                var playersJson = await _gameStateService.SerializeAllPlayersAsync();
                var snapshotData = new
                {
                    type = "snapshot",
                    players = JsonSerializer.Deserialize<object>(playersJson)
                };

                await _connections.SendToAllAsync(snapshotData);
            }
            catch (Exception ex)
            {
                _logger.LogError("Error sending snapshots", ex);
            }
        }

        private async Task CloseSocketAsync(WebSocket socket, string reason)
        {
            try
            {
                if (socket.State == WebSocketState.Open)
                {
                    await socket.CloseAsync(WebSocketCloseStatus.InternalServerError, reason, CancellationToken.None);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning($"Error closing socket: {ex.Message}");
            }
        }

        public void Dispose()
        {
            _snapshotTimer?.Dispose();
        }
    }
}
