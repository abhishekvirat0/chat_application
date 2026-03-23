namespace Backend.Utilities
{
    using Backend.Models;

    public static class MessageValidator
    {
        public static bool IsValid(ChatMessage message)
        {
            if (message == null) return false;
            // Basic validation
            if (string.IsNullOrEmpty(message.Type) || string.IsNullOrEmpty(message.SenderId))
                return false;

            return true;
        }
    }
}
