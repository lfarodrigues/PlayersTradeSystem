using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using TradeSystem.Interfaces;
using TradeSystem.Models;

namespace TradeSystem.Controllers
{
    public class GameController
    {
        private readonly IGameStateManager _gameStateManager;
        private readonly IWebSocketClient _webSocketClient;
        private readonly ILogger _logger;

        public User? CurrentUser => _gameStateManager.CurrentUser;
        public IReadOnlyDictionary<string, PlayerInfo> ConnectedPlayers => _gameStateManager.ConnectedPlayers;
        public bool IsConnected => _webSocketClient.IsConnected;
        public bool IsLoggedIn => CurrentUser != null;

        // Expose game state events
        public event Action<User>? OnUserLogin
        {
            add => _gameStateManager.OnUserLogin += value;
            remove => _gameStateManager.OnUserLogin -= value;
        }

        public event Action? OnUserLogout
        {
            add => _gameStateManager.OnUserLogout += value;
            remove => _gameStateManager.OnUserLogout -= value;
        }

        public event Action<PlayerInfo>? OnPlayerJoined
        {
            add => _gameStateManager.OnPlayerJoined += value;
            remove => _gameStateManager.OnPlayerJoined -= value;
        }

        public event Action<string>? OnPlayerLeft
        {
            add => _gameStateManager.OnPlayerLeft += value;
            remove => _gameStateManager.OnPlayerLeft -= value;
        }

        public event Action<List<PlayerInfo>>? OnPlayersUpdated
        {
            add => _gameStateManager.OnPlayersUpdated += value;
            remove => _gameStateManager.OnPlayersUpdated -= value;
        }

        // WebSocket connection events
        public event Action<string>? OnConnectionEstablished
        {
            add => _webSocketClient.OnConnectionEstablished += value;
            remove => _webSocketClient.OnConnectionEstablished -= value;
        }

        public event Action<string>? OnConnectionLost
        {
            add => _webSocketClient.OnConnectionLost += value;
            remove => _webSocketClient.OnConnectionLost -= value;
        }

        public GameController(IGameStateManager gameStateManager, IWebSocketClient webSocketClient, ILogger logger)
        {
            _gameStateManager = gameStateManager ?? throw new ArgumentNullException(nameof(gameStateManager));
            _webSocketClient = webSocketClient ?? throw new ArgumentNullException(nameof(webSocketClient));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task ConnectAsync(string serverUri)
        {
            if (string.IsNullOrEmpty(serverUri))
                throw new ArgumentException("Server URI cannot be null or empty", nameof(serverUri));

            if (IsConnected)
            {
                _logger.LogWarning("Already connected to server");
                return;
            }

            try
            {
                await _webSocketClient.ConnectAsync(serverUri);
                _logger.LogInfo($"Connected to server: {serverUri}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to connect to server: {serverUri}", ex);
                throw;
            }
        }

        public async Task DisconnectAsync()
        {
            if (!IsConnected)
            {
                _logger.LogWarning("Not connected to server");
                return;
            }

            try
            {
                if (IsLoggedIn)
                {
                    await _gameStateManager.LogoutAsync();
                }

                await _webSocketClient.DisconnectAsync();
                _logger.LogInfo("Disconnected from server");
            }
            catch (Exception ex)
            {
                _logger.LogError("Error during disconnect", ex);
                throw;
            }
        }

        public async Task LoginAsync(string username)
        {
            if (string.IsNullOrEmpty(username))
                throw new ArgumentException("Username cannot be null or empty", nameof(username));

            if (!IsConnected)
                throw new InvalidOperationException("Not connected to server");

            if (IsLoggedIn)
                throw new InvalidOperationException("Already logged in");

            try
            {
                await _gameStateManager.LoginAsync(username);
                _logger.LogInfo($"Login initiated for user: {username}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to login user: {username}", ex);
                throw;
            }
        }

        public async Task LogoutAsync()
        {
            if (!IsLoggedIn)
            {
                _logger.LogWarning("Not logged in");
                return;
            }

            try
            {
                await _gameStateManager.LogoutAsync();
                _logger.LogInfo("User logged out");
            }
            catch (Exception ex)
            {
                _logger.LogError("Error during logout", ex);
                throw;
            }
        }

        public async Task MovePlayerAsync(int x, int y)
        {
            if (!IsLoggedIn)
                throw new InvalidOperationException("Not logged in");

            if (x < 0 || y < 0)
                throw new ArgumentException("Coordinates cannot be negative");

            try
            {
                await _gameStateManager.SendPlayerMovementAsync(x, y);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Failed to move player to ({x}, {y})", ex);
                throw;
            }
        }

        public PlayerInfo? GetPlayer(string playerName)
        {
            if (string.IsNullOrEmpty(playerName))
                return null;

            return _gameStateManager.GetPlayer(playerName);
        }

        public List<PlayerInfo> GetAllPlayers()
        {
            return new List<PlayerInfo>(ConnectedPlayers.Values);
        }

        public List<PlayerInfo> GetPlayersExceptCurrent()
        {
            var allPlayers = GetAllPlayers();
            if (CurrentUser != null)
            {
                allPlayers.RemoveAll(p => p.Name == CurrentUser.PlayerInfo.Name);
            }
            return allPlayers;
        }

        public bool CanMovePlayer()
        {
            return IsLoggedIn && IsConnected;
        }

        public bool CanLogin()
        {
            return IsConnected && !IsLoggedIn;
        }

        public bool CanLogout()
        {
            return IsLoggedIn;
        }

        public Point GetCurrentPlayerPosition()
        {
            return CurrentUser?.PlayerInfo.Position ?? Point.Empty;
        }

        public string GetCurrentPlayerName()
        {
            return CurrentUser?.PlayerInfo.Name ?? string.Empty;
        }

        public Color GetCurrentPlayerColor()
        {
            return CurrentUser?.PlayerInfo.Color ?? Color.White;
        }

        public int GetPlayerCount()
        {
            return ConnectedPlayers.Count;
        }

        public bool IsPlayerOnline(string playerName)
        {
            if (string.IsNullOrEmpty(playerName))
                return false;

            return ConnectedPlayers.ContainsKey(playerName);
        }
    }
}
