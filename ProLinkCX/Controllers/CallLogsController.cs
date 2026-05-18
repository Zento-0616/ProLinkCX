using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProLinkCX.Data;
using ProLinkCX.Models;
using ProLinkCX.Services;

namespace ProLinkCX.Controllers
{
    [Authorize]
    public class CallLogsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly AuditService _audit;

        public CallLogsController(ApplicationDbContext context, AuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        // GET: CallLogs
        public async Task<IActionResult> Index()
        {
            string me = User.Identity?.Name ?? "Unknown_Identity";
            var query = _context.CallLogs.AsQueryable();

            // Role-based filtering logic
            if (!User.IsInRole("Admin") && !User.IsInRole("Super Administrator") && !User.IsInRole("TL") && !User.IsInRole("QA"))
            {
                query = query.Where(c => c.AgentEmail == me);
            }

            var logs = await query.OrderByDescending(c => c.CreatedAt).ToListAsync();
            return View(logs);
        }

        // GET: CallLogs/Create
        public IActionResult Create(string cust, string num, string dir = "Inbound")
        {
            var model = new CallLog
            {
                CustomerName = cust ?? "",
                PhoneNumber = num ?? "",
                Direction = dir
            };
            return View(model);
        }

        // POST: CallLogs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("CallLogID,CustomerName,PhoneNumber,DurationInSeconds,Disposition,Direction")] CallLog callLog)
        {
            if (ModelState.IsValid)
            {
                string currentUserEmail = User.Identity?.Name ?? "Unknown_Node";
                callLog.AgentEmail = currentUserEmail;
                callLog.CreatedAt = DateTime.Now;

                _context.Add(callLog);
                await _context.SaveChangesAsync();

                _audit.LogAction(currentUserEmail, $"EXECUTED_CALL_SAVE: {callLog.Direction} interaction with {callLog.CustomerName}", "Operations");

                return RedirectToAction(nameof(Index));
            }
            return View(callLog);
        }

        // GET: CallLogs/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var callLog = await _context.CallLogs.FirstOrDefaultAsync(m => m.CallLogID == id);
            if (callLog == null) return NotFound();

            return View(callLog);
        }

        // GET: CallLogs/Edit/5
        [Authorize(Roles = "Admin,Super Administrator,TL,QA")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var callLog = await _context.CallLogs.FindAsync(id);
            if (callLog == null) return NotFound();
            return View(callLog);
        }

        // POST: CallLogs/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Super Administrator,TL,QA")]
        public async Task<IActionResult> Edit(int id, [Bind("CallLogID,AgentEmail,CustomerName,PhoneNumber,DurationInSeconds,Disposition,Direction,CreatedAt")] CallLog callLog)
        {
            if (id != callLog.CallLogID) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(callLog);
                    await _context.SaveChangesAsync();

                    string adminName = User.Identity?.Name ?? "Unknown_Admin";
                    _audit.LogAction(adminName, $"MODIFIED_CALL_LOG: REF_{id}", "Management");
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CallLogExists(callLog.CallLogID)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(callLog);
        }

        // GET: CallLogs/Delete/5
        [Authorize(Roles = "Admin,Super Administrator")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var callLog = await _context.CallLogs.FirstOrDefaultAsync(m => m.CallLogID == id);
            if (callLog == null) return NotFound();

            return View(callLog);
        }

        // POST: CallLogs/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Super Administrator")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var callLog = await _context.CallLogs.FindAsync(id);
            if (callLog != null)
            {
                _context.CallLogs.Remove(callLog);

                string adminName = User.Identity?.Name ?? "Unknown_Admin";
                _audit.LogAction(adminName, $"PERMANENT_DELETE: Call Log REF_{id}", "Administration");
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool CallLogExists(int id)
        {
            return _context.CallLogs.Any(e => e.CallLogID == id);
        }
    }
}