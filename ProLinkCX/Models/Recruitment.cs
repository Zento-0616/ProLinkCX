using System.ComponentModel.DataAnnotations;

namespace ProLinkCX.Models
{
    public class JobPosition
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public string Title { get; set; }
        public string Department { get; set; }
        public bool IsOpen { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    public class Candidate
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public string Name { get; set; }
        public string TargetPosition { get; set; }
        public string CurrentStage { get; set; } = "Screening";
        public DateTime AppliedDate { get; set; } = DateTime.Now;
        public DateTime? InterviewDate { get; set; }
    }
}