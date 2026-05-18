using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProLinkCX.Data;
using System.Linq;

namespace ProLinkCX.Controllers
{
    [Authorize]
    public class CustomerHistoryController : Controller
    {
        private readonly ApplicationDbContext _context;
        public CustomerHistoryController(ApplicationDbContext context) => _context = context;

        public IActionResult Index(string searchName)
        {
            if (string.IsNullOrEmpty(searchName)) return View();

            ViewBag.CustomerName = searchName;
            ViewBag.Tickets = _context.Tickets.Where(t => t.CustomerName.Contains(searchName)).ToList();
            ViewBag.Calls = _context.CallLogs.Where(c => c.CustomerName.Contains(searchName)).ToList();
            ViewBag.Orders = _context.Orders.Where(o => o.CustomerName.Contains(searchName)).ToList();

            return View();
        }
    }
}