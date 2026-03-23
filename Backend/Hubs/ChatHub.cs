using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;
using System.Linq;
using System;
using Backend.Models;
using Backend.Services;
using Backend.Utilities;

namespace Backend.Hubs
{
    public class ChatHub : Hub
    {
        private readonly IChatService _chatService;

        public ChatHub(IChatService chatService)
        {
            _chatService = chatService;
        }

        public override async Task OnConnectedAsync()
        {
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var user = _chatService.GetUserByConnectionId(Context.ConnectionId);
            if (user != null)
            {
                _chatService.RemoveUser(Context.ConnectionId);
                // Broadcast presence update
                await Clients.Others.SendAsync("ReceiveMessage", new ChatMessage
                {
                    Type = "presence",
                    SenderId = user.UserId,
                    Data = "offline"
                });
            }
            await base.OnDisconnectedAsync(exception);
        }

        public async Task SendMessage(ChatMessage message)
        {
            if (!MessageValidator.IsValid(message))
            {
                await Clients.Caller.SendAsync("ReceiveMessage", new ChatMessage
                {
                    Type = "error",
                    Data = "Invalid message format"
                });
                return;
            }

            _chatService.UpdateLastActive(Context.ConnectionId);

            if (message.Type == "connect")
            {
                var existingUser = _chatService.GetUserByUserId(message.SenderId);
                if (existingUser != null)
                {
                    _chatService.RemoveUser(existingUser.ConnectionId);
                }

                _chatService.AddUser(new User
                {
                    ConnectionId = Context.ConnectionId,
                    UserId = message.SenderId,
                    PublicKey = message.Data,
                    IsOnline = true,
                    LastActive = DateTime.UtcNow
                });

                var users = _chatService.GetOnlineUsers().Where(u => u.UserId != message.SenderId);
                foreach (var u in users)
                {
                    await Clients.Caller.SendAsync("ReceiveMessage", new ChatMessage
                    {
                        Type = "presence",
                        SenderId = u.UserId,
                        Data = u.PublicKey
                    });
                }
                
                await Clients.Others.SendAsync("ReceiveMessage", new ChatMessage
                {
                    Type = "presence",
                    SenderId = message.SenderId,
                    Data = message.Data
                });
            }
            else
            {
                var targetUser = _chatService.GetUserByUserId(message.ReceiverId);
                if (targetUser != null && targetUser.IsOnline)
                {
                    await Clients.Client(targetUser.ConnectionId).SendAsync("ReceiveMessage", message);
                }
                else
                {
                    await Clients.Caller.SendAsync("ReceiveMessage", new ChatMessage
                    {
                        Type = "error",
                        Data = "User not found or offline"
                    });
                }
            }
        }
    }
}
