using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProLinkCX.Models
{
    /// <summary>
    /// PROLINK CX - CALL INTERACTION LEDGER MODEL
    /// Tracks WebRTC session metadata, duration, and QA Auditing results.
    /// </summary>
    public class CallLog
    {
        [Key]
        public int CallLogID { get; set; }

        public string? CallSid { get; set; }

        [Required]
        [Display(Name = "Customer Name")]
        public string CustomerName { get; set; }

        [Required]
        [Display(Name = "Phone Number")]
        public string PhoneNumber { get; set; }

        [NotMapped]
        public string CustomerNumber
        {
            get { return PhoneNumber; }
            set { PhoneNumber = value; }
        }

        [Required]
        public string Direction { get; set; } = "Inbound";

        public string? AgentEmail { get; set; }

        [Display(Name = "Agent Name")]
        public string? AgentName { get; set; }

        [Display(Name = "Duration (Sec)")]
        public int DurationInSeconds { get; set; }

        [Required]
        [Display(Name = "Final Disposition")]
        public string Disposition { get; set; }

        // ============================================================
        // NEW QA AUDITING PROPERTIES
        // ============================================================

        [Display(Name = "Quality Score")]
        [Range(0, 5, ErrorMessage = "Score must be between 1 and 5 stars")]
        public int? QualityScore { get; set; }

        [Display(Name = "Coaching Feedback")]
        public string? CoachingFeedback { get; set; }

        // ============================================================

        [Display(Name = "Timestamp")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // ✅ NEW FIELDS FOR DURATION TRACKING
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
    }
}