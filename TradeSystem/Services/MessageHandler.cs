using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using TradeSystem.Interfaces;

namespace TradeSystem.Services
{
    public class MessageHandler : IMessageHandler
    {
        private readonly Dictionary<string, Func<string, Task>> _handlers = new();
        private readonly ILogger _logger;

        public MessageHandler(ILogger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void RegisterHandler<T>(string messageType, Func<T, Task> handler) where T : class
        {
            if (string.IsNullOrEmpty(messageType))
                throw new ArgumentException("Message type cannot be null or empty", nameof(messageType));
            
            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            _handlers[messageType] = async (json) =>
            {
                try
                {
                    var message = JsonSerializer.Deserialize<T>(json);
                    if (message != null)
                    {
                        await handler(message);
                    }
                }
                catch (JsonException ex)
                {
                    _logger.LogError($"Failed to deserialize message of type {messageType}", ex);
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Error handling message of type {messageType}", ex);
                }
            };
        }

        public void RegisterHandler(string messageType, Func<string, Task> handler)
        {
            if (string.IsNullOrEmpty(messageType))
                throw new ArgumentException("Message type cannot be null or empty", nameof(messageType));
            
            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            _handlers[messageType] = handler;
        }

        public async Task HandleMessageAsync(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                _logger.LogWarning("Received empty message");
                return;
            }

            try
            {
                using var doc = JsonDocument.Parse(message);
                var root = doc.RootElement;

                if (!root.TryGetProperty("type", out var typeProp))
                {
                    _logger.LogWarning("Message missing 'type' property");
                    return;
                }

                var messageType = typeProp.GetString();
                if (string.IsNullOrEmpty(messageType))
                {
                    _logger.LogWarning("Message type is null or empty");
                    return;
                }

                if (_handlers.TryGetValue(messageType, out var handler))
                {
                    await handler(message);
                }
                else
                {
                    _logger.LogWarning($"No handler registered for message type: {messageType}");
                }
            }
            catch (JsonException ex)
            {
                _logger.LogError("Failed to parse message JSON", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError("Unexpected error handling message", ex);
            }
        }

        public void UnregisterHandler(string messageType)
        {
            if (!string.IsNullOrEmpty(messageType))
            {
                _handlers.Remove(messageType);
            }
        }

        public void UnregisterAllHandlers()
        {
            _handlers.Clear();
        }
    }
}
