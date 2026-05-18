using System.ComponentModel.DataAnnotations;

namespace ProLinkCX.Models
{
    public class ChatMessage
    {
        [Key] public int Id { get; set; }
        [Required] public string SenderEmail { get; set; }
        public string? ReceiverRole { get; set; }
        public string? ReceiverEmail { get; set; }
        [Required] public string Message { get; set; }
        public string? FileName { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public bool IsDirectMessage { get; set; }
    }
}