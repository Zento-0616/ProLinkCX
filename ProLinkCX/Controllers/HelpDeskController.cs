using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProLinkCX.Data;
using ProLinkCX.Models;
using ProLinkCX.Services;
using System;
using System.Linq;

namespace ProLinkCX.Controllers
{
    [Authorize]
    public class HelpDeskController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly AuditService _audit;

        public HelpDeskController(ApplicationDbContext context, AuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        public IActionResult Index()
        {
            if (User.IsInRole("Admin")) return RedirectToAction("AdminDashboard", "Dashboard");

            string me = User.Identity?.Name ?? "";

            _audit.LogAction(me, "Accessed Internal Help Desk Portal", "Support");

            IQueryable<Ticket> ticketsQuery = _context.Tickets;

            if (User.IsInRole("IT Security"))
            {
                ticketsQuery = ticketsQuery.Where(t => t.Category == "IT Support" || t.SenderEmail == me);
            }
            else if (User.IsInRole("HR"))
            {
                ticketsQuery = ticketsQuery.Where(t => t.Category == "HR Support" || t.SenderEmail == me);
            }
            else if (User.IsInRole("QA"))
            {
                ticketsQuery = ticketsQuery.Where(t => t.Category == "QA Support" || t.SenderEmail == me);
            }
            else
            {
                ticketsQuery = ticketsQuery.Where(t => t.SenderEmail == me);
            }

                var resultList = ticketsQuery.OrderByDescending(t => t.CreatedAt).ToList();

            ViewBag.OpenCount = resultList.Count(t => t.Status == "Open");
            ViewBag.InProgressCount = resultList.Count(t => t.Status == "In Progress" || t.Status == "Pending");
            ViewBag.ResolvedToday = resultList.Count(t => t.Status == "Resolved" && t.CreatedAt.Date == DateTime.Today);

            return View(resultList);
        }

        [HttpPost]
        [ValidateAntiForgeryToken] 
        public IActionResult Create(string subject, string category)
        {
            if (string.IsNullOrEmpty(subject) || string.IsNullOrEmpty(category))
            {
                return RedirectToAction("Index");
            }

            var ticket = new Ticket
            {
                SenderEmail = User.Identity?.Name ?? "Unknown_Node",
                CustomerName = "INTERNAL_STAFF_REQUEST",
                Subject = subject,
                Category = category, 
                Status = "Open",
                Priority = "High", 
                CreatedAt = DateTime.Now
            };

            _context.Tickets.Add(ticket);
            _context.SaveChanges();

            _audit.LogAction(ticket.SenderEmail, $"Generated {category} Signal: {subject}", "Support");

            return RedirectToAction("Index");
        }
    }
}