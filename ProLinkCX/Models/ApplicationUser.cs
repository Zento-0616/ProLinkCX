using Microsoft.AspNetCore.Identity;

namespace ProLinkCX.Models
{
    public class ApplicationUser : IdentityUser
    {
        // Custom security fields as requested
        public int FailedLoginAttempts { get; set; } = 0;
        public string AccountStatus { get; set; } = "Active"; // Active / Locked
        public DateTime? LockDateTime { get; set; }
    }
}