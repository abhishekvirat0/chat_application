namespace Backend.Services
{
    using Backend.Models;
    using System.Collections.Generic;

    public interface IChatService
    {
        void AddUser(User user);
        void RemoveUser(string connectionId);
        User? GetUserByConnectionId(string connectionId);
        User? GetUserByUserId(string userId);
        IEnumerable<User> GetOnlineUsers();
        void UpdateLastActive(string connectionId);
    }
}
