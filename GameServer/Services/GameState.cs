using System.Collections.Concurrent;
using System.Text.Json;
using GameServer.Models;

namespace GameServer.Services
{
    public static class GameState
    {
        private static readonly ConcurrentDictionary<string, PlayerInfo> _players = new();
        private static readonly ConcurrentDictionary<string, DateTime> _lastUpdate = new();

        public static IReadOnlyDictionary<string, PlayerInfo> Players => _players;

        public static PlayerInfo GetPlayerInfo(string name)
        {
            var random = new Random();
            string RandomColor() => $"#{random.Next(0x1000000):X6}";

            var player = new PlayerInfo
            {
                Name = name,
                X = 100,
                Y = 100,
                Color = RandomColor()
            };

            _lastUpdate[name] = DateTime.UtcNow;
            return player;
        }

        public static void AddPlayer(PlayerInfo player)
        {
            _players[player.Name] = player;
            _lastUpdate[player.Name] = DateTime.UtcNow;
        }

        public static void UpdatePlayer(string name, int x, int y)
        {
            if (_players.TryGetValue(name, out var p))
            {
                p.X = x;
                p.Y = y;
                _lastUpdate[name] = DateTime.UtcNow;
            }
        }

        public static void RemoveInactive(TimeSpan timeout)
        {
            var now = DateTime.UtcNow;
            foreach (var kvp in _lastUpdate)
            {
                if ((now - kvp.Value) > timeout)
                {
                    _players.TryRemove(kvp.Key, out _);
                    _lastUpdate.TryRemove(kvp.Key, out _);
                    Console.WriteLine($"Jogador {kvp.Key} removido por inatividade.");
                }
            }
        }

        public static string SerializeAll()
        {
            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };
            return JsonSerializer.Serialize(_players.Values, options);
        }
    }
}
