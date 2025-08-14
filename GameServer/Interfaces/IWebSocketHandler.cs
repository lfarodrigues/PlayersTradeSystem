using System.Net.WebSockets;

namespace GameServer.Interfaces
{
    public interface IWebSocketHandler
    {
        Task HandleConnectionAsync(WebSocket socket);
        Task SendSnapshotsAsync();
    }
}
