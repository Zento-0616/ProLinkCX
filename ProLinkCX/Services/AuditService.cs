using ProLinkCX.Data;
using ProLinkCX.Models;
using System;

namespace ProLinkCX.Services
{
    public class AuditService
    {
        private readonly ApplicationDbContext _context;

        public AuditService(ApplicationDbContext context)
        {
            _context = context;
        }

        // Updated signature with optional parameters to maintain backward compatibility
        public void LogAction(string user, string action, string module, string role = "N/A", string page = "Internal_Kernel")
        {
            var log = new AuditLog
            {
                UserEmail = user,
                ActionPerformed = action,
                ModuleName = module,
                Timestamp = DateTime.UtcNow.AddHours(8),
                UserRole = role,
                PageAccessed = page
            };

            _context.AuditLogs.Add(log);
            _context.SaveChanges();
        }
    }
}