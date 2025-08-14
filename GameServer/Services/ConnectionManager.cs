using GameServer.Interfaces;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace GameServer.Services
{
    public class ConnectionManager : IConnectionManager
    {
        private readonly ConcurrentDictionary<string, WebSocket> _clients = new();
        private readonly Interfaces.ILogger _logger;

        public int ClientCount => _clients.Count;

        public ConnectionManager(Interfaces.ILogger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public bool AddClient(string connectionId, WebSocket socket)
        {
            if (string.IsNullOrEmpty(connectionId))
            {
                _logger.LogWarning("Attempted to add client with null or empty connection ID");
                return false;
            }

            if (socket == null)
            {
                _logger.LogWarning("Attempted to add null WebSocket");
                return false;
            }

            var result = _clients.TryAdd(connectionId, socket);
            if (result)
            {
                _logger.LogInfo($"Client added: {connectionId}. Total clients: {ClientCount}");
            }
            else
            {
                _logger.LogWarning($"Failed to add client: {connectionId} (already exists)");
            }

            return result;
        }

        public bool RemoveClient(string connectionId)
        {
            if (string.IsNullOrEmpty(connectionId))
            {
                _logger.LogWarning("Attempted to remove client with null or empty connection ID");
                return false;
            }

            var result = _clients.TryRemove(connectionId, out var removedSocket);
            if (result)
            {
                _logger.LogInfo($"Client removed: {connectionId}. Total clients: {ClientCount}");
                
                // Clean up the socket if it's still open
                if (removedSocket?.State == WebSocketState.Open)
                {
                    try
                    {
                        _ = Task.Run(async () =>
                        {
                            try
                            {
                                await removedSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client removed", CancellationToken.None);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning($"Error closing WebSocket for {connectionId}: {ex.Message}");
                            }
                        });
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning($"Error scheduling WebSocket cleanup for {connectionId}: {ex.Message}");
                    }
                }
            }
            else
            {
                _logger.LogWarning($"Failed to remove client: {connectionId} (not found)");
            }

            return result;
        }

        public WebSocket? GetClient(string connectionId)
        {
            if (string.IsNullOrEmpty(connectionId))
            {
                return null;
            }

            _clients.TryGetValue(connectionId, out var socket);
            return socket;
        }

        public IEnumerable<WebSocket> GetAllClients()
        {
            return _clients.Values.Where(socket => socket.State == WebSocketState.Open).ToList();
        }

        public IEnumerable<WebSocket> All => GetAllClients();

        public bool IsClientConnected(string connectionId)
        {
            if (string.IsNullOrEmpty(connectionId))
            {
                return false;
            }

            var socket = GetClient(connectionId);
            return socket?.State == WebSocketState.Open;
        }

        public async Task SendAsync(WebSocket socket, object data)
        {
            if (socket == null)
            {
                _logger.LogWarning("Attempted to send message to null WebSocket");
                return;
            }

            if (socket.State != WebSocketState.Open)
            {
                _logger.LogWarning("Attempted to send message to closed WebSocket");
                return;
            }

            try
            {
                var json = JsonSerializer.Serialize(data, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });
                
                var buffer = Encoding.UTF8.GetBytes(json);
                
                await socket.SendAsync(
                    new ArraySegment<byte>(buffer),
                    WebSocketMessageType.Text,
                    true,
                    CancellationToken.None
                );
            }
            catch (WebSocketException ex)
            {
                _logger.LogError($"WebSocket error while sending message: {ex.Message}", ex);
                
                // Remove the client if the connection is broken
                var connectionId = _clients.FirstOrDefault(kvp => kvp.Value == socket).Key;
                if (!string.IsNullOrEmpty(connectionId))
                {
                    RemoveClient(connectionId);
                }
                
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Unexpected error while sending message: {ex.Message}", ex);
                throw;
            }
        }

        public async Task SendToAllAsync(object data)
        {
            var clients = GetAllClients().ToList();
            if (!clients.Any())
            {
                return;
            }

            var tasks = clients.Select(async client =>
            {
                try
                {
                    await SendAsync(client, data);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning($"Failed to send message to a client: {ex.Message}");
                }
            });

            await Task.WhenAll(tasks);
        }

        public async Task SendToAllExceptAsync(object data, WebSocket excludeSocket)
        {
            var clients = GetAllClients().Where(client => client != excludeSocket).ToList();
            if (!clients.Any())
            {
                return;
            }

            var tasks = clients.Select(async client =>
            {
                try
                {
                    await SendAsync(client, data);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning($"Failed to send message to a client: {ex.Message}");
                }
            });

            await Task.WhenAll(tasks);
        }
    }
}
