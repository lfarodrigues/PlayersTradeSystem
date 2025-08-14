using GameServer.Interfaces;
using GameServer.Models;
using System.Collections.Concurrent;
using System.Text.Json;

namespace GameServer.Services
{
    public class GameStateService : IGameStateService
    {
        private readonly ConcurrentDictionary<string, PlayerInfo> _players = new();
        private readonly ConcurrentDictionary<string, DateTime> _lastUpdate = new();
        private readonly Interfaces.ILogger _logger;
        private readonly Random _random = new();

        public GameStateService(Interfaces.ILogger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<PlayerInfo> GetPlayerInfoAsync(string name)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("Name cannot be null or empty", nameof(name));

            if (_players.TryGetValue(name, out var existingPlayer))
            {
                return await Task.FromResult(existingPlayer);
            }

            var player = new PlayerInfo
            {
                Name = name,
                X = 100,
                Y = 100,
                Color = GenerateRandomColor()
            };

            _lastUpdate[name] = DateTime.UtcNow;
            _logger.LogInfo($"Created new player info for: {name}");
            
            return await Task.FromResult(player);
        }

        public async Task AddPlayerAsync(PlayerInfo player)
        {
            if (player == null)
                throw new ArgumentNullException(nameof(player));

            if (string.IsNullOrEmpty(player.Name))
                throw new ArgumentException("Player name cannot be null or empty");

            _players[player.Name] = player;
            _lastUpdate[player.Name] = DateTime.UtcNow;
            
            _logger.LogInfo($"Player added to game state: {player.Name}");
            await Task.CompletedTask;
        }

        public async Task UpdatePlayerAsync(string name, int x, int y)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("Name cannot be null or empty", nameof(name));

            if (x < 0 || y < 0)
                throw new ArgumentException("Coordinates cannot be negative");

            if (_players.TryGetValue(name, out var player))
            {
                player.X = x;
                player.Y = y;
                player.LastUpdate = DateTime.UtcNow;
                _lastUpdate[name] = DateTime.UtcNow;
            }
            else
            {
                _logger.LogWarning($"Attempted to update position for non-existent player: {name}");
            }

            await Task.CompletedTask;
        }

        public async Task<IEnumerable<PlayerInfo>> GetAllPlayersAsync()
        {
            var players = _players.Values.ToList();
            return await Task.FromResult(players);
        }

        public async Task RemovePlayerAsync(string name)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("Name cannot be null or empty", nameof(name));

            var playerRemoved = _players.TryRemove(name, out _);
            var updateRemoved = _lastUpdate.TryRemove(name, out _);

            if (playerRemoved)
            {
                _logger.LogInfo($"Player removed from game state: {name}");
            }
            else
            {
                _logger.LogWarning($"Attempted to remove non-existent player: {name}");
            }

            await Task.CompletedTask;
        }

        public async Task RemoveInactivePlayersAsync(TimeSpan timeout)
        {
            var now = DateTime.UtcNow;
            var inactivePlayers = new List<string>();

            foreach (var kvp in _lastUpdate)
            {
                if ((now - kvp.Value) > timeout)
                {
                    inactivePlayers.Add(kvp.Key);
                }
            }

            foreach (var playerName in inactivePlayers)
            {
                _players.TryRemove(playerName, out _);
                _lastUpdate.TryRemove(playerName, out _);
                _logger.LogInfo($"Removed inactive player: {playerName}");
            }

            if (inactivePlayers.Any())
            {
                _logger.LogInfo($"Removed {inactivePlayers.Count} inactive players");
            }

            await Task.CompletedTask;
        }

        public async Task<string> SerializeAllPlayersAsync()
        {
            try
            {
                var players = _players.Values.ToList();
                var options = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                };
                
                var json = JsonSerializer.Serialize(players, options);
                
                return await Task.FromResult(json);
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to serialize players", ex);
                throw;
            }
        }

        private string GenerateRandomColor()
        {
            var color = $"#{_random.Next(0x1000000):X6}";
            return color;
        }

        public int GetPlayerCount()
        {
            return _players.Count;
        }

        public bool HasPlayer(string name)
        {
            return !string.IsNullOrEmpty(name) && _players.ContainsKey(name);
        }

        public async Task<PlayerInfo?> GetPlayerAsync(string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;

            _players.TryGetValue(name, out var player);
            return await Task.FromResult(player);
        }
    }
}
