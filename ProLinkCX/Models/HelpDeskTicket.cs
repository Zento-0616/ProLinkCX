using System.ComponentModel.DataAnnotations;

namespace ProLinkCX.Models
{
    public class HelpDeskTicket
    {
        [Key]
        public int TicketID { get; set; }

        [Required]
        public string SenderEmail { get; set; }

        [Required]
        public string CustomerName { get; set; }

        [Required]
        public string Subject { get; set; }

        [Required]
        public string Category { get; set; }

        public string Status { get; set; } = "Open";

        public string Priority { get; set; } = "Normal";

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}