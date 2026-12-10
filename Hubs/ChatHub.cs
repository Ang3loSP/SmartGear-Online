using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SmartGear_Online.Data;
using SmartGear_Online.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace SmartGear_Online.Hubs
{
    /// <summary>
    /// QUESTION 11.5 &amp; 11.6: SignalR Hub for real-time chat.
    /// FIX: _connectedUsers and _typingUsers are now ConcurrentDictionary
    /// to prevent race conditions from the background typing-clear task.
    /// </summary>
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly ILogger<ChatHub> _logger;
        private readonly ApplicationDbContext _db;

        // FIX: ConcurrentDictionary is thread-safe — no lock required
        private static readonly ConcurrentDictionary<string, UserConnection> _connectedUsers = new();
        private static readonly ConcurrentDictionary<string, DateTime> _typingUsers = new();

        public ChatHub(ILogger<ChatHub> logger, ApplicationDbContext db)
        {
            _logger = logger;
            _db = db;
        }

        // ================================================
        // CONNECTION HANDLING
        // ================================================

        public override async Task OnConnectedAsync()
        {
            var userId = Context.UserIdentifier;
            var userName = Context.User?.Identity?.Name ?? "Unknown";
            var isAdmin = Context.User?.IsInRole("Admin") ?? false;

            _connectedUsers[Context.ConnectionId] = new UserConnection
            {
                UserId = userId ?? string.Empty,
                UserName = userName,
                ConnectionId = Context.ConnectionId,
                IsAdmin = isAdmin,
                ConnectedAt = DateTime.Now
            };

            _logger.LogInformation(
                "User {UserName} connected. ConnectionId: {ConnectionId}. IsAdmin: {IsAdmin}",
                userName, Context.ConnectionId, isAdmin);

            if (!isAdmin)
            {
                await Clients.Group("Admins").SendAsync("UserConnected", new
                {
                    UserName = userName,
                    Message = userName + " has joined the chat",
                    Timestamp = DateTime.Now.ToString("HH:mm:ss")
                });
            }

            if (isAdmin)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
                await SendActiveUsersToAdmin(Context.ConnectionId);
            }

            await Clients.All.SendAsync("UserCountUpdated", GetActiveUserCount());

            // Replay recent message history so a (re)connecting client sees
            // what was said while they were offline — this is what lets an
            // admin catch up on customer messages they missed.
            var history = await _db.ChatMessages
                .OrderByDescending(c => c.Timestamp)
                .Take(50)
                .OrderBy(c => c.Timestamp)
                .Select(c => new
                {
                    userName = c.UserName,
                    message = c.Message,
                    timestamp = c.Timestamp.ToString("yyyy-MM-dd HH:mm"),
                    userId = c.UserId,
                    isAdmin = c.IsAdmin,
                    isPrivate = c.IsPrivate
                })
                .ToListAsync();

            if (history.Count > 0)
            {
                await Clients.Caller.SendAsync("ReceiveMessageHistory", history);
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            if (_connectedUsers.TryRemove(Context.ConnectionId, out var user))
            {
                var userName = user.UserName;
                var isAdmin = user.IsAdmin;

                // FIX: TryRemove is atomic on ConcurrentDictionary
                _typingUsers.TryRemove(user.UserId, out _);

                _logger.LogInformation("User {UserName} disconnected", userName);

                if (!isAdmin)
                {
                    await Clients.Group("Admins").SendAsync("UserDisconnected", new
                    {
                        UserName = userName,
                        Message = userName + " has left the chat",
                        Timestamp = DateTime.Now.ToString("HH:mm:ss")
                    });
                }

                await Clients.All.SendAsync("UserCountUpdated", GetActiveUserCount());
                await UpdateActiveUsersList();
            }

            await base.OnDisconnectedAsync(exception);
        }

        // ================================================
        // QUESTION 11.5: MESSAGE SENDING
        // ================================================

        public async Task SendMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
                return;

            var userId = Context.UserIdentifier;
            var userName = Context.User?.Identity?.Name ?? "Anonymous";
            var isAdmin = Context.User?.IsInRole("Admin") ?? false;
            var now = DateTime.Now;

            if (message.Length > 500)
            {
                await Clients.Caller.SendAsync("ErrorMessage", "Message too long (max 500 characters)");
                return;
            }

            var messageData = new ChatMessage
            {
                UserName = userName,
                Message = message,
                Timestamp = now.ToString("HH:mm:ss"),
                IsAdmin = isAdmin,
                UserId = userId ?? string.Empty
            };

            // Persist before broadcasting so the message survives disconnects
            // and can be replayed to anyone who connects later.
            _db.ChatMessages.Add(new Models.ChatMessage
            {
                UserId = messageData.UserId,
                UserName = messageData.UserName,
                Message = messageData.Message,
                Timestamp = now,
                IsAdmin = messageData.IsAdmin,
                IsPrivate = false
            });
            await _db.SaveChangesAsync();

            await Clients.All.SendAsync("ReceiveMessage", messageData);
        }

        // ================================================
        // QUESTION 11.5: TYPING INDICATOR
        // FIX: background task uses ConcurrentDictionary safely
        // ================================================

        public async Task UserTyping(string userName, bool isTyping)
        {
            if (string.IsNullOrWhiteSpace(userName))
                return;

            var userId = Context.UserIdentifier;
            if (userId == null)
                return;

            if (isTyping)
            {
                _typingUsers[userId] = DateTime.Now;

                // Background clear — safe because ConcurrentDictionary is thread-safe
                _ = Task.Run(async () =>
                {
                    await Task.Delay(3000);
                    if (_typingUsers.TryGetValue(userId, out var lastTyping) &&
                        (DateTime.Now - lastTyping).TotalSeconds >= 3)
                    {
                        _typingUsers.TryRemove(userId, out _);
                        await Clients.All.SendAsync("UserTyping", userName, false);
                    }
                });
            }
            else
            {
                _typingUsers.TryRemove(userId, out _);
            }

            await Clients.All.SendAsync("UserTyping", userName, isTyping);
        }

        // ================================================
        // QUESTION 11.6: PRIVATE MESSAGING
        // ================================================

        public async Task SendPrivateMessage(string targetUserId, string message)
        {
            var senderName = Context.User?.Identity?.Name ?? "Anonymous";
            var isAdmin = Context.User?.IsInRole("Admin") ?? false;

            if (string.IsNullOrWhiteSpace(message))
                return;

            // Same length cap as the public SendMessage — prevents a private
            // message from being used to spam a user's inbox.
            if (message.Length > 500)
            {
                await Clients.Caller.SendAsync("ErrorMessage", "Message too long (max 500 characters)");
                return;
            }

            var targetConnection = _connectedUsers.Values
                .FirstOrDefault(u => u.UserId == targetUserId);

            if (targetConnection != null)
            {
                var now = DateTime.Now;
                var privateMessage = new ChatMessage
                {
                    UserName = senderName,
                    Message = message,
                    Timestamp = now.ToString("HH:mm:ss"),
                    IsAdmin = isAdmin,
                    IsPrivate = true,
                    UserId = Context.UserIdentifier ?? string.Empty
                };

                // Persist private messages too so neither party loses them.
                _db.ChatMessages.Add(new Models.ChatMessage
                {
                    UserId = privateMessage.UserId,
                    UserName = privateMessage.UserName,
                    Message = privateMessage.Message,
                    Timestamp = now,
                    IsAdmin = privateMessage.IsAdmin,
                    IsPrivate = true,
                    TargetUserId = targetUserId
                });
                await _db.SaveChangesAsync();

                await Clients.Client(targetConnection.ConnectionId)
                    .SendAsync("ReceivePrivateMessage", privateMessage);

                await Clients.Caller.SendAsync("PrivateMessageSent", privateMessage);
            }
        }

        // ================================================
        // QUESTION 11.6: ACTIVE USERS (Admin only)
        // ================================================

        public async Task<List<ActiveUserInfo>> GetActiveUsers()
        {
            if (!(Context.User?.IsInRole("Admin") ?? false))
                return new List<ActiveUserInfo>();

            var activeUsers = _connectedUsers.Values
                .Where(u => !u.IsAdmin)
                .Select(u => new ActiveUserInfo
                {
                    UserId = u.UserId,
                    UserName = u.UserName,
                    ConnectedAt = u.ConnectedAt,
                    IsTyping = _typingUsers.ContainsKey(u.UserId)
                })
                .ToList();

            return await Task.FromResult(activeUsers);
        }

        // ------------------------------------------------
        // Private helpers
        // ------------------------------------------------

        private int GetActiveUserCount() => _connectedUsers.Count;

        private async Task SendActiveUsersToAdmin(string adminConnectionId)
        {
            var activeUsers = _connectedUsers.Values
                .Where(u => !u.IsAdmin)
                .Select(u => new
                {
                    u.UserName,
                    u.ConnectedAt,
                    IsTyping = _typingUsers.ContainsKey(u.UserId)
                })
                .ToList();

            await Clients.Client(adminConnectionId).SendAsync("ActiveUsersList", activeUsers);
        }

        private async Task UpdateActiveUsersList()
        {
            var activeUsers = _connectedUsers.Values
                .Where(u => !u.IsAdmin)
                .Select(u => new
                {
                    u.UserName,
                    u.ConnectedAt,
                    IsTyping = _typingUsers.ContainsKey(u.UserId)
                })
                .ToList();

            await Clients.Group("Admins").SendAsync("ActiveUsersList", activeUsers);
        }
    }

    // ------------------------------------------------
    // DTOs
    // ------------------------------------------------

    public class UserConnection
    {
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string ConnectionId { get; set; } = string.Empty;
        public bool IsAdmin { get; set; }
        public DateTime ConnectedAt { get; set; }
    }

    public class ChatMessage
    {
        public string UserName { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Timestamp { get; set; } = string.Empty;
        public bool IsAdmin { get; set; }
        public string UserId { get; set; } = string.Empty;
        public bool IsPrivate { get; set; } = false;
    }

    public class ActiveUserInfo
    {
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public DateTime ConnectedAt { get; set; }
        public bool IsTyping { get; set; }
        public string ConnectedAtDisplay => ConnectedAt.ToString("HH:mm:ss");
    }
}
