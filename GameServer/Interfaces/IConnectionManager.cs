using GameServer.Models;
using System.Net.WebSockets;

namespace GameServer.Interfaces
{
    public interface IConnectionManager
    {
        bool AddClient(string connectionId, WebSocket socket);
        bool RemoveClient(string connectionId);
        WebSocket? GetClient(string connectionId);
        IEnumerable<WebSocket> GetAllClients();
        Task SendAsync(WebSocket socket, object data);
        Task SendToAllAsync(object data);
        Task SendToAllExceptAsync(object data, WebSocket excludeSocket);
        int ClientCount { get; }
        bool IsClientConnected(string connectionId);
    }
}
