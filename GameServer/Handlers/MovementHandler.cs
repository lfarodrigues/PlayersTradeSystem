using GameServer.Services;
using System.Text.Json;

namespace GameServer.Handlers
{
    public class MovementHandler
    {
        private readonly ConnectionManager _connections;

        public MovementHandler(ConnectionManager connections)
        {
            _connections = connections;
        }

        public async Task HandleAsync(JsonElement json, string connectionId)
        {
            if (!json.TryGetProperty("name", out var nameProp) ||
                !json.TryGetProperty("x", out var xProp) ||
                !json.TryGetProperty("y", out var yProp))
                return;

            string name = nameProp.GetString();
            int x = xProp.GetInt32();
            int y = yProp.GetInt32();

            // Atualiza posição no estado do jogo
            GameState.UpdatePlayer(name, x, y);

            // Monta mensagem de atualização
            var updateMsg = new
            {
                type = "player_move",
                name,
                x,
                y
            };

            // Propaga para todos EXCETO o jogador que moveu
            var senderSocket = _connections.GetClient(connectionId);
            foreach (var client in _connections.All.Where(c => c != senderSocket))
            {
                await _connections.SendAsync(client, updateMsg);
            }
        }
    }
}
