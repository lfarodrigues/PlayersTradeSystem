using GameServer.Interfaces;
using System.Collections.Concurrent;
using System.Text.Json;

namespace GameServer.Services
{
    public class MessageHandler : IMessageHandler
    {
        private readonly ConcurrentDictionary<string, Func<JsonElement, string, Task>> _handlers = new();
        private readonly Interfaces.ILogger _logger;

        public MessageHandler(Interfaces.ILogger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void RegisterHandler(string messageType, Func<JsonElement, string, Task> handler)
        {
            if (string.IsNullOrEmpty(messageType))
                throw new ArgumentException("Message type cannot be null or empty", nameof(messageType));

            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            _handlers[messageType] = handler;
            _logger.LogDebug($"Registered handler for message type: {messageType}");
        }

        public void UnregisterHandler(string messageType)
        {
            if (!string.IsNullOrEmpty(messageType) && _handlers.TryRemove(messageType, out _))
            {
                _logger.LogDebug($"Unregistered handler for message type: {messageType}");
            }
        }

        public async Task HandleMessageAsync(string message, string connectionId)
        {
            if (string.IsNullOrEmpty(message))
            {
                _logger.LogWarning("Received empty message");
                return;
            }

            if (string.IsNullOrEmpty(connectionId))
            {
                _logger.LogWarning("Received message with empty connection ID");
                return;
            }

            try
            {
                using var doc = JsonDocument.Parse(message);
                var root = doc.RootElement;

                if (!root.TryGetProperty("type", out var typeProp))
                {
                    _logger.LogWarning($"Message missing 'type' property from connection {connectionId}");
                    return;
                }

                var messageType = typeProp.GetString();
                if (string.IsNullOrEmpty(messageType))
                {
                    _logger.LogWarning($"Message type is null or empty from connection {connectionId}");
                    return;
                }

                if (_handlers.TryGetValue(messageType, out var handler))
                {
                    await handler(root, connectionId);
                }
                else
                {
                    _logger.LogWarning($"No handler registered for message type: {messageType} from connection {connectionId}");
                }
            }
            catch (JsonException ex)
            {
                _logger.LogError($"Failed to parse message JSON from connection {connectionId}", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Unexpected error handling message from connection {connectionId}", ex);
            }
        }

        public void RegisterAllHandlers()
        {
            _handlers.Clear();
            _logger.LogInfo("Cleared all message handlers");
        }

        public int GetHandlerCount()
        {
            return _handlers.Count;
        }

        public IEnumerable<string> GetRegisteredMessageTypes()
        {
            return _handlers.Keys.ToList();
        }
    }
}
