using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProLinkCX.Data;
using ProLinkCX.Models;
using ProLinkCX.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ProLinkCX.Controllers
{
   
    [Authorize]
    public class ChatController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly AuditService _audit;

        public ChatController(ApplicationDbContext context, AuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        /// <summary>
        /// Loads the primary chat interface. Handles dynamic hub assignment 
        /// and RBAC gating for departmental channels.
        /// </summary>
        /// <param name="channel">The target hub name or user email for DMs.</param>
        public async Task<IActionResult> Index(string? channel = null)
        {
            string me = User.Identity?.Name ?? "Unknown_Identity";

            if (string.IsNullOrEmpty(channel))
            {
                if (User.IsInRole("Super Administrator") || User.IsInRole("Admin"))
                    channel = "Admin Hub";
                else if (User.IsInRole("IT Security"))
                    channel = "IT Support Hub";
                else if (User.IsInRole("HR"))
                    channel = "HR Hub";
                else if (User.IsInRole("QA"))
                    channel = "QA Hub";
                else
                    channel = "Agent Hub"; 
            }

            ViewBag.CurrentChannel = channel;

            bool isPrivileged = User.IsInRole("Super Administrator") || User.IsInRole("Admin");

            if (channel == "IT Support Hub" && !User.IsInRole("IT Security") && !isPrivileged)
                return RedirectToAction("Index", "Dashboard");

            if (channel == "QA Hub" && !User.IsInRole("QA") && !isPrivileged)
                return RedirectToAction("Index", "Dashboard");

            if (channel == "HR Hub" && !User.IsInRole("HR") && !isPrivileged)
                return RedirectToAction("Index", "Dashboard");

            if (channel == "Agent Hub" && !User.IsInRole("Agent") && !User.IsInRole("TL") && !isPrivileged)
                return RedirectToAction("Index", "Dashboard");

            ViewBag.RecentPeople = await _context.ChatMessages
                .Where(m => m.SenderEmail == me || m.ReceiverEmail == me)
                .OrderByDescending(m => m.Timestamp)
                .Select(m => m.SenderEmail == me ? m.ReceiverEmail : m.SenderEmail)
                .Where(e => !string.IsNullOrEmpty(e) && e.Contains("@"))
                .Distinct()
                .Take(10)
                .ToListAsync();

            IQueryable<ChatMessage> query = _context.ChatMessages;

            if (channel.Contains("@")) 
            {
                query = query.Where(m =>
                    (m.SenderEmail == me && m.ReceiverEmail == channel) ||
                    (m.SenderEmail == channel && m.ReceiverEmail == me)
                );

                ViewBag.DisplayName = channel.Contains("@") ? channel.Split('@')[0].ToUpper() : channel.ToUpper();
            }
            else 
            {
                query = query.Where(m => m.ReceiverRole == channel && m.IsDirectMessage == false);
                ViewBag.DisplayName = channel.ToUpper();
            }

            _audit.LogAction(me, $"INITIALIZED_SECURE_SIGNAL: {channel}", "Communication_Hub");

            var messages = await query.OrderBy(m => m.Timestamp).ToListAsync();

            return View(messages);
        }

        /// <summary>
        /// Tactical search node to find colleagues within the ProLink CX Identity table.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> SearchUser(string query)
        {
            if (string.IsNullOrEmpty(query) || query.Length < 2)
                return Json(new List<object>());

            string me = User.Identity?.Name ?? "SYSTEM";

            var users = await _context.Users
                .Where(u => (u.Email.Contains(query) || u.UserName.Contains(query)) && u.Email != me)
                .Select(u => new {
                    email = u.Email,
                    name = u.UserName
                })
                .Take(5)
                .ToListAsync();

            return Json(users);
        }
    }
}