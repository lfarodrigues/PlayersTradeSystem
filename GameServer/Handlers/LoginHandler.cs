using GameServer.Interfaces;
using GameServer.Models;
using System.Net.WebSockets;
using System.Text.Json;
using System.Linq;

namespace GameServer.Handlers
{
    public class LoginHandler
    {
        private readonly IUserService _userService;
        private readonly IConnectionManager _connectionManager;
        private readonly IGameStateService _gameStateService;
        private readonly GameServer.Interfaces.ILogger _logger;

        public LoginHandler(
            IUserService userService, 
            IConnectionManager connectionManager,
            IGameStateService gameStateService,
            GameServer.Interfaces.ILogger logger)
        {
            _userService = userService;
            _connectionManager = connectionManager;
            _gameStateService = gameStateService;
            _logger = logger;
        }

        public async Task HandleAsync(JsonElement json, string connectionId)
        {
            try
            {
                if (!json.TryGetProperty("username", out var usernameProp))
                {
                    _logger.LogWarning($"Login request without username from connection {connectionId}");
                    return;
                }

                var username = usernameProp.GetString();
                if (string.IsNullOrEmpty(username))
                {
                    _logger.LogWarning($"Empty username from connection {connectionId}");
                    return;
                }

                var user = await _userService.GetUserByNameAsync(username);
                if (user == null)
                {
                    var errorSocket = _connectionManager.GetClient(connectionId);
                    if (errorSocket != null)
                    {
                        await _connectionManager.SendAsync(errorSocket, new { type = "login_error", message = "Usuário não encontrado" });
                    }
                    _logger.LogWarning($"User not found: {username}");
                    return;
                }

                await _userService.UpdateUserConnectionIdAsync(user.Id, connectionId);
                var socket = _connectionManager.GetClient(connectionId);
                if (socket == null)
                {
                    _logger.LogError($"Socket not found for connection {connectionId}");
                    return;
                }

                var playerInfo = await _gameStateService.GetPlayerInfoAsync(username);
                await _gameStateService.AddPlayerAsync(playerInfo);

                var allPlayers = await _gameStateService.GetAllPlayersAsync();
                var playersJsonArray = allPlayers
                    .Select(player => ((GameServer.Models.PlayerInfo)player).Serialize())
                    .ToArray();

                var playersJson = "[" + string.Join(",", playersJsonArray) + "]";

                await _connectionManager.SendAsync(socket, new { type = "login_ok", id = connectionId, username = user.Name });
                await _connectionManager.SendAsync(socket, new { type = "players_list", players = JsonDocument.Parse(playersJson).RootElement });

                _logger.LogInfo($"Client {username} logged in with connectionId = {connectionId}");

                var newPlayerJson = JsonDocument.Parse(((GameServer.Models.PlayerInfo)playerInfo).Serialize()).RootElement;
                var newPlayerMsg = new { type = "new_player", player = newPlayerJson };
                
                foreach (var client in _connectionManager.GetAllClients().Where(c => c != socket))
                {
                    await _connectionManager.SendAsync(client, newPlayerMsg);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error handling login for connection {connectionId}", ex);
            }
        }
    }
}
