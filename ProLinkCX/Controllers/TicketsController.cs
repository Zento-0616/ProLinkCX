using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ProLinkCX.Data;
using ProLinkCX.Models;
using ProLinkCX.Services;
using Microsoft.AspNetCore.SignalR;
using ProLinkCX.Hubs;

namespace ProLinkCX.Controllers
{
    [Authorize]
    public class TicketsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly AuditService _audit;
        private readonly EmailService _emailService;
        private readonly IHubContext<NotificationHub> _hub;

        public TicketsController(ApplicationDbContext context, AuditService audit, EmailService emailService, IHubContext<NotificationHub> hub)
        {
            _context = context;
            _audit = audit;
            _emailService = emailService;
            _hub = hub;
        }

        public async Task<IActionResult> Index()
        {
            string me = (User.Identity?.Name ?? "").ToLower();
            IQueryable<Ticket> query = _context.Tickets;

            if (User.IsInRole("Super Administrator") || User.IsInRole("Admin") || User.IsInRole("TL"))
            {
                _audit.LogAction(me, "Accessed Master Operational Ledger", "Security");
            }
            else if (User.IsInRole("IT Security"))
            {
                query = query.Where(t => t.Category == "IT Support" || t.Category == "Internal Support" || t.Category == "Technical");
                _audit.LogAction(me, "Accessed Infrastructure Support Queue", "IT_Support");
            }
            else if (User.IsInRole("HR"))
            {
                query = query.Where(t => t.Category == "HR Support" || t.SenderEmail.ToLower() == me);
            }
            else if (User.IsInRole("Agent"))
            {
                query = query.Where(t => t.SenderEmail.ToLower() == me || t.AssignedTo.ToLower() == me || t.SenderEmail == "INBOUND_GATEWAY" || t.Category == "Inbound Email");
            }
            else
            {
                query = query.Where(t => t.SenderEmail.ToLower() == me);
            }

            return View(await query.OrderByDescending(t => t.CreatedAt).ToListAsync());
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var ticket = await _context.Tickets.FirstOrDefaultAsync(m => m.TicketID == id);
            if (ticket == null) return NotFound();
            return View(ticket);
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("TicketID,CustomerName,Subject,Description,Status,Priority,Category,SenderEmail")] Ticket ticket)
        {
            if (ModelState.IsValid)
            {
                // ✅ STANDARDIZE IDENTITY: Always lowercase for SignalR group matching
                ticket.SenderEmail = (User.Identity?.Name ?? "Unknown_Node").ToLower();
                // ✅ Standardize to UTC for global server compatibility
                ticket.CreatedAt = DateTime.UtcNow;
                if (string.IsNullOrEmpty(ticket.Status)) ticket.Status = "Pending";

                _context.Add(ticket);
                await _context.SaveChangesAsync();

                try
                {
                    string tlEmail = "Lazarus.aeo30@gmail.com";
                    await _emailService.SendTicketSignal(tlEmail, ticket.CustomerName, ticket.Subject, ticket.Priority, ticket.Category);
                }
                catch (Exception ex)
                {
                    _audit.LogAction("SYSTEM", $"GMAIL_DISPATCH_FAILURE: {ex.Message}", "System");
                }
                return RedirectToAction(nameof(Index));
            }
            return View(ticket);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var ticket = await _context.Tickets.FindAsync(id);
            return View(ticket);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("TicketID,CustomerName,Subject,Description,Status,Priority,Category,SenderEmail,AssignedTo,CreatedAt,ClosedAt")] Ticket ticket)
        {
            if (id != ticket.TicketID) return NotFound();
            if (ModelState.IsValid)
            {
                try
                {
                    // ✅ Standardize to UTC for global server compatibility
                    if (ticket.Status == "Resolved" || ticket.Status == "Closed") ticket.ClosedAt = DateTime.UtcNow;
                    _context.Update(ticket);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TicketExists(ticket.TicketID)) return NotFound(); else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(ticket);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var ticket = await _context.Tickets.FindAsync(id);
            if (ticket == null) return Json(new { success = false });

            ticket.Status = status;
            if (status == "Resolved" || status == "Closed")
            {
                // ✅ Standardize to UTC for global server compatibility
                ticket.ClosedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                // ============================================================
                // AUTOMATION: REAL-TIME ACHIEVEMENT PULSE
                // ============================================================
                // Comparison logic adjusted for PH Timezone (+8 hours)
                var solvedToday = await _context.Tickets.CountAsync(t => (t.Status == "Resolved" || t.Status == "Closed") && t.ClosedAt.Value.AddHours(8).Date == DateTime.UtcNow.AddHours(8).Date);

                int[] milestones = { 5, 10, 25, 50, 75, 100 };
                if (milestones.Contains(solvedToday))
                {
                    await _hub.Clients.All.SendAsync("ReceiveBroadcast", "SYSTEM", $"OPERATIONAL MILESTONE: {solvedToday} signals cleared today! Excellent work team.");
                }
            }
            else
            {
                ticket.ClosedAt = null;
                await _context.SaveChangesAsync();
            }

            return Json(new { success = true });
        }

        [Authorize(Roles = "Admin,Super Administrator")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var ticket = await _context.Tickets.FirstOrDefaultAsync(m => m.TicketID == id);
            return View(ticket);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var ticket = await _context.Tickets.FindAsync(id);
            if (ticket != null) _context.Tickets.Remove(ticket);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool TicketExists(int id) => _context.Tickets.Any(e => e.TicketID == id);
    }
}