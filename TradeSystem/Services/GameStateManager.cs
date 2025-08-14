using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TradeSystem.Interfaces;
using TradeSystem.Models;

namespace TradeSystem.Services
{
    public class GameStateManager : IGameStateManager
    {
        private readonly IWebSocketClient _webSocketClient;
        private readonly ILogger _logger;
        private readonly Dictionary<string, PlayerInfo> _connectedPlayers = new();
        private readonly object _lockObject = new();

        public User? CurrentUser { get; private set; }
        public IReadOnlyDictionary<string, PlayerInfo> ConnectedPlayers => _connectedPlayers;

        // Eventos de estado
        public event Action<User>? OnUserLogin;
        public event Action? OnUserLogout;
        public event Action<PlayerInfo>? OnPlayerJoined;
        public event Action<string>? OnPlayerLeft;
        public event Action<List<PlayerInfo>>? OnPlayersUpdated;

        public GameStateManager(IWebSocketClient webSocketClient, ILogger logger)
        {
            _webSocketClient = webSocketClient ?? throw new ArgumentNullException(nameof(webSocketClient));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            
            RegisterWebSocketEvents();
        }

        private void RegisterWebSocketEvents()
        {
            _webSocketClient.OnLoginSuccess += HandleLoginSuccess;
            _webSocketClient.OnNewPlayer += HandleNewPlayer;
            _webSocketClient.OnPlayersUpdated += HandlePlayersUpdated;
            _webSocketClient.OnConnectionLost += HandleConnectionLost;
        }

        public async Task LoginAsync(string username)
        {
            if (string.IsNullOrEmpty(username))
            {
                throw new ArgumentException("Username cannot be null or empty", nameof(username));
            }

            if (!_webSocketClient.IsConnected)
            {
                throw new InvalidOperationException("WebSocket is not connected");
            }

            try
            {
                await _webSocketClient.SendLoginAsync(username);
                _logger.LogInfo($"Login request sent for user: {username}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to send login request for user: {username}", ex);
                throw;
            }
        }

        public async Task LogoutAsync()
        {
            if (CurrentUser == null)
            {
                _logger.LogWarning("No user currently logged in");
                return;
            }

            var username = CurrentUser.PlayerInfo.Name;
            CurrentUser = null;
            
            lock (_lockObject)
            {
                _connectedPlayers.Clear();
            }

            _logger.LogInfo($"User logged out: {username}");
            OnUserLogout?.Invoke();
        }

        public void AddPlayer(PlayerInfo player)
        {
            if (player == null)
                throw new ArgumentNullException(nameof(player));

            lock (_lockObject)
            {
                if (!_connectedPlayers.ContainsKey(player.Name))
                {
                    _connectedPlayers[player.Name] = player;
                    _logger.LogInfo($"Player added: {player.Name}");
                    OnPlayerJoined?.Invoke(player);
                }
                else
                {
                    _connectedPlayers[player.Name] = player; // Update existing player
                }
            }
        }

        public void RemovePlayer(string playerName)
        {
            if (string.IsNullOrEmpty(playerName))
                return;

            lock (_lockObject)
            {
                if (_connectedPlayers.Remove(playerName))
                {
                    _logger.LogInfo($"Player removed: {playerName}");
                    OnPlayerLeft?.Invoke(playerName);
                }
            }
        }

        public void UpdatePlayers(List<PlayerInfo> players)
        {
            if (players == null)
                return;

            lock (_lockObject)
            {
                _connectedPlayers.Clear();
                foreach (var player in players)
                {
                    _connectedPlayers[player.Name] = player;
                }
            }

            OnPlayersUpdated?.Invoke(players);
        }

        public PlayerInfo? GetPlayer(string playerName)
        {
            if (string.IsNullOrEmpty(playerName))
                return null;

            lock (_lockObject)
            {
                return _connectedPlayers.TryGetValue(playerName, out var player) ? player : null;
            }
        }

        public async Task SendPlayerMovementAsync(int x, int y)
        {
            if (CurrentUser == null)
            {
                _logger.LogWarning("Cannot send movement: no user logged in");
                return;
            }

            try
            {
                await _webSocketClient.SendPlayerMovementAsync(CurrentUser.PlayerInfo.Name, x, y);
                
                // Update local position
                CurrentUser.PlayerInfo.Position = new System.Drawing.Point(x, y);
            }
            catch (Exception ex)
            {
                _logger.LogError("Failed to send player movement", ex);
                throw;
            }
        }

        // Event handlers
        private void HandleLoginSuccess(string userId)
        {
            if (!string.IsNullOrEmpty(_webSocketClient.Username))
            {
                var playerInfo = new PlayerInfo
                {
                    Name = _webSocketClient.Username,
                    Position = new System.Drawing.Point(100, 100), // Default position
                    Color = System.Drawing.Color.Blue // Default color
                };

                CurrentUser = new User(playerInfo);
                
                _logger.LogInfo($"User successfully logged in: {_webSocketClient.Username}");
                OnUserLogin?.Invoke(CurrentUser);
            }
        }

        private void HandleNewPlayer(PlayerInfo player)
        {
            AddPlayer(player);
        }

        private void HandlePlayersUpdated(List<PlayerInfo> players)
        {
            UpdatePlayers(players);
        }

        private void HandleConnectionLost(string reason)
        {
            _logger.LogWarning($"Connection lost: {reason}");
            
            if (CurrentUser != null)
            {
                var username = CurrentUser.PlayerInfo.Name;
                CurrentUser = null;
                
                lock (_lockObject)
                {
                    _connectedPlayers.Clear();
                }
                
                OnUserLogout?.Invoke();
            }
        }
    }
}
