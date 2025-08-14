using GameServer.Models;

namespace GameServer.Interfaces
{
    public interface IUserService
    {
        Task<User?> GetUserByNameAsync(string name);
        Task<User?> GetUserAsync(int id);
        Task<bool> UpdateUserConnectionIdAsync(int userId, string connectionId);
        Task<IEnumerable<User>> GetAllUsersAsync();
        Task<User> CreateUserAsync(string name, string displayName);
        Task<bool> DeleteUserAsync(int userId);
    }
}
