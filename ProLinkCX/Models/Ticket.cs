using System;
using System.ComponentModel.DataAnnotations;

namespace ProLinkCX.Models
{
    public class Ticket
    {
        [Key]
        public int TicketID { get; set; }

        [Display(Name = "Sender")]
        public string? SenderEmail { get; set; }

        [Required(ErrorMessage = "Customer name is required")]
        [Display(Name = "Customer Name")]
        public string CustomerName { get; set; }

        [Required]
        [StringLength(200)]
        public string Subject { get; set; }

        [Display(Name = "Detailed Description")]
        public string? Description { get; set; }

        public string? Category { get; set; }

        public string Status { get; set; } = "Open";

        public string Priority { get; set; } = "Medium";

        [Display(Name = "Assigned To")]
        public string? AssignedTo { get; set; }

        public bool IsEmailValidated { get; set; }

        [Display(Name = "Date Created")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ClosedAt { get; set; }
    }
}