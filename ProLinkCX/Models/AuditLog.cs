using System;
using System.ComponentModel.DataAnnotations;

namespace ProLinkCX.Models
{
    public class AuditLog
    {
        [Key]
        public int AuditLogID { get; set; }

        [Display(Name = "Origin Identity")]
        public string? UserEmail { get; set; }

        [Required]
        [Display(Name = "Protocol Action")]
        public string ActionPerformed { get; set; }

        [Display(Name = "Source Module")]
        public string? ModuleName { get; set; }

        [Display(Name = "Alert Level")]
        public string Severity { get; set; } = "Information";

        public string? IPAddress { get; set; }

        [Display(Name = "Execution Timestamp")]
        public DateTime Timestamp { get; set; } = DateTime.UtcNow.AddHours(8);

        // ✅ ADDED FOR SECURITY ENHANCEMENT
        public string? UserRole { get; set; }
        public string? PageAccessed { get; set; }
    }
}