using GameServer.Interfaces;
using GameServer.Models;
using System.Collections.Concurrent;

namespace GameServer.Services
{
    public class UserService : IUserService
    {
        private readonly ConcurrentDictionary<int, User> _users = new();
        private readonly Interfaces.ILogger _logger;
        private int _nextUserId = 3; // Start after predefined users

        public UserService(Interfaces.ILogger logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            InitializeDefaultUsers();
        }

        private void InitializeDefaultUsers()
        {
            // "Banco de dados" em memória
            var defaultUsers = new[]
            {
                new User(0, "luis", "Luis Filipe"),
                new User(1, "maria", "Maria Souza"),
                new User(2, "joao", "João Silva")
            };

            foreach (var user in defaultUsers)
            {
                _users.TryAdd(user.Id, user);
            }

            _logger.LogInfo($"Initialized {defaultUsers.Length} default users");
        }

        public async Task<User?> GetUserByNameAsync(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                _logger.LogWarning("Attempted to get user with null or empty name");
                return null;
            }

            var user = _users.Values.FirstOrDefault(u =>
                string.Equals(u.Name, name, StringComparison.OrdinalIgnoreCase));

            if (user != null)
            {
                _logger.LogDebug($"User found by name: {name}");
            }
            else
            {
                _logger.LogWarning($"User not found by name: {name}");
            }

            return await Task.FromResult(user);
        }

        public async Task<User?> GetUserAsync(int id)
        {
            var user = _users.TryGetValue(id, out var foundUser) ? foundUser : null;
            
            if (user != null)
            {
                _logger.LogDebug($"User found by ID: {id}");
            }
            else
            {
                _logger.LogWarning($"User not found by ID: {id}");
            }

            return await Task.FromResult(user);
        }

        public async Task<bool> UpdateUserConnectionIdAsync(int userId, string connectionId)
        {
            if (string.IsNullOrEmpty(connectionId))
            {
                _logger.LogWarning("Attempted to update user with null or empty connection ID");
                return false;
            }

            if (_users.TryGetValue(userId, out var user))
            {
                var oldConnectionId = user.ConnectionId;
                user.ConnectionId = connectionId;
                
                _logger.LogInfo($"Updated connection ID for user {userId} from '{oldConnectionId}' to '{connectionId}'");
                return await Task.FromResult(true);
            }

            _logger.LogWarning($"Failed to update connection ID: User {userId} not found");
            return await Task.FromResult(false);
        }

        public async Task<IEnumerable<User>> GetAllUsersAsync()
        {
            var users = _users.Values.ToList();
            return await Task.FromResult(users);
        }

        public async Task<User> CreateUserAsync(string name, string displayName)
        {
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException("Name cannot be null or empty", nameof(name));

            if (string.IsNullOrEmpty(displayName))
                throw new ArgumentException("Display name cannot be null or empty", nameof(displayName));

            // Check if user already exists
            var existingUser = await GetUserByNameAsync(name);
            if (existingUser != null)
            {
                throw new InvalidOperationException($"User with name '{name}' already exists");
            }

            var userId = Interlocked.Increment(ref _nextUserId);
            var newUser = new User(userId, name, displayName);
            
            if (_users.TryAdd(userId, newUser))
            {
                _logger.LogInfo($"Created new user: {name} (ID: {userId})");
                return newUser;
            }

            throw new InvalidOperationException("Failed to create user");
        }

        public async Task<bool> DeleteUserAsync(int userId)
        {
            if (_users.TryRemove(userId, out var removedUser))
            {
                _logger.LogInfo($"Deleted user: {removedUser.Name} (ID: {userId})");
                return await Task.FromResult(true);
            }

            _logger.LogWarning($"Failed to delete user: User {userId} not found");
            return await Task.FromResult(false);
        }
    }
}
