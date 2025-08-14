using System.Text.Json;

namespace GameServer.Interfaces
{
    public interface IMessageHandler
    {
        Task HandleMessageAsync(string message, string connectionId);
        void RegisterHandler(string messageType, Func<JsonElement, string, Task> handler);
        void UnregisterHandler(string messageType);
    }
}
