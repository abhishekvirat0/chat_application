namespace Backend.Models
{
    public class ChatMessage
    {
        public string Type { get; set; } = string.Empty; // connect, handshake, chat, typing, presence, error
        public string SenderId { get; set; } = string.Empty;
        public string ReceiverId { get; set; } = string.Empty;
        public string Data { get; set; } = string.Empty;
        public string Signature { get; set; } = string.Empty;
    }
}
