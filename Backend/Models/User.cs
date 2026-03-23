namespace Backend.Models
{
    public class User
    {
        public string ConnectionId { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string PublicKey { get; set; } = string.Empty;
        public bool IsOnline { get; set; } = false;
        public DateTime LastActive { get; set; }
    }
}
