using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartGear_Online.Models
{
    /// <summary>
    /// Persisted chat message. Survives disconnects and page reloads so
    /// customers &amp; admins can scroll back through conversation history
    /// instead of losing every message sent while the other party was
    /// offline.
    /// </summary>
    public class ChatMessage
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [StringLength(256)]
        public string UserName { get; set; } = string.Empty;

        [Required]
        public string Message { get; set; } = string.Empty;

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        public bool IsAdmin { get; set; }

        public bool IsPrivate { get; set; }

        /// <summary>Only set for private messages.</summary>
        public string? TargetUserId { get; set; }
    }
}
