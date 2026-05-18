using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProLinkCX.Data;
using System.Linq;

namespace ProLinkCX.Controllers
{
    [Authorize(Roles = "Admin,IT Security")]
    public class AuditLogsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AuditLogsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var logs = _context.AuditLogs.OrderByDescending(a => a.Timestamp).ToList();
            return View(logs);
        }
    }
}