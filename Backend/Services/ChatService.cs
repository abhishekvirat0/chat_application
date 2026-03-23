using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System;
using Backend.Models;

namespace Backend.Services
{
    public class ChatService : IChatService
    {
        private readonly ConcurrentDictionary<string, User> _usersByConnection = new();
        private readonly ConcurrentDictionary<string, string> _connectionByUser = new();

        public void AddUser(User user)
        {
            _usersByConnection[user.ConnectionId] = user;
            _connectionByUser[user.UserId] = user.ConnectionId;
        }

        public void RemoveUser(string connectionId)
        {
            if (_usersByConnection.TryRemove(connectionId, out var user))
            {
                _connectionByUser.TryRemove(user.UserId, out _);
            }
        }

        public User? GetUserByConnectionId(string connectionId)
        {
            _usersByConnection.TryGetValue(connectionId, out var user);
            return user;
        }

        public User? GetUserByUserId(string userId)
        {
            if (_connectionByUser.TryGetValue(userId, out var connectionId))
            {
                return GetUserByConnectionId(connectionId);
            }
            return null;
        }

        public IEnumerable<User> GetOnlineUsers()
        {
            return _usersByConnection.Values.ToList();
        }

        public void UpdateLastActive(string connectionId)
        {
            if (_usersByConnection.TryGetValue(connectionId, out var user))
            {
                user.LastActive = DateTime.UtcNow;
            }
        }
    }
}
