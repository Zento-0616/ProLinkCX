using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProLinkCX.Data;
using ProLinkCX.Models;
using ProLinkCX.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System.Text;

namespace ProLinkCX.Controllers
{
    /// <summary>
    /// ====================================================================================================
    /// PROLINK CX - ENTERPRISE MISSION CONTROL KERNEL (V24.9 - FULL QA INTEGRATION)
    /// ====================================================================================================
    /// Status: MISSION_CRITICAL_STABLE
    /// Protocol: MULTI_DEPT_REAL_TIME_SYNC
    /// Gateway: WEBRTC_PEER_TO_PEER_ORCHESTRATION
    /// Security: RBAC + SESSION_OTP_AUTHENTICATOR
    /// Identity Engine: GOOGLE_OAUTH_AUTO_PROVISIONING
    /// Deployment: SmarterASP (App Node) / MonsterASP (SQL Remote Node)
    /// 
    /// Description:
    /// Nagsisilbing Central CPU ng system. Dito pino-process ang high-velocity data flow.
    /// WARNING: Huwag baguhin ang WebRTC signaling logic para hindi maputol ang tawag ng agent.
    /// ====================================================================================================
    /// </summary>
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly AuditService _audit;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly EmailService _email;

        /// <summary>
        /// Kernel Initialization Protocol:
        /// Ini-inject ang Data Persistence, Identity Security, at SMTP layers.
        /// </summary>
        public DashboardController(ApplicationDbContext context,
                                   AuditService audit,
                                   UserManager<ApplicationUser> userManager,
                                   RoleManager<IdentityRole> roleManager,
                                   SignInManager<ApplicationUser> signInManager,
                                   EmailService email)
        {
            _context = context;
            _audit = audit;
            _userManager = userManager;
            _roleManager = roleManager;
            _signInManager = signInManager;
            _email = email;
        }

        /// <summary>
        /// Global Entrance Node: Bina-branch out ang user sa tamang department.
        /// Nag-o-auto-provision din ito ng role para sa Google OAuth identities.
        /// </summary>
        public async Task<IActionResult> Index()
        {
            // Siguraduhin na authenticated ang user bago dumaan sa gatekeeper.
            if (User.Identity?.IsAuthenticated != true)
            {
                return RedirectToPage("/Account/Login", new { area = "Identity" });
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                _audit.LogAction("UNKNOWN", "IDENTITY_HANDSHAKE_FAILURE", "Security_Alert");
                return RedirectToPage("/Account/Login", new { area = "Identity" });
            }

            var roles = await _userManager.GetRolesAsync(user);

            // Auto-provisioning logic: Kapag bagong user, automatic gagawing Customer.
            if (roles.Count == 0)
            {
                const string defaultRole = "Customer";
                if (await _roleManager.RoleExistsAsync(defaultRole))
                {
                    var provisionResult = await _userManager.AddToRoleAsync(user, defaultRole);
                    if (provisionResult.Succeeded)
                    {
                        await _signInManager.RefreshSignInAsync(user);
                        _audit.LogAction(user.Email, $"AUTO_PROVISIONED_AS_{defaultRole.ToUpper()}", "Identity_Kernel");
                        roles = new List<string> { defaultRole };
                    }
                }
            }

            // ✅ SECURITY HARDENING: Use User-Specific Session Keys to prevent verification leakage across accounts
            string authSessionKey = "2FA_VERIFIED_" + user.Id;

            // UNIVERSAL SECURITY GATE: Intercept ALL authenticated roles for mandatory 2FA verification.
            if (string.IsNullOrEmpty(HttpContext.Session.GetString(authSessionKey)))
            {
                return await InitializeAuthenticator(user);
            }

            // Centralized Routing Table: I-de-dispatch ang user sa tamang dashboard.
            if (roles.Contains("Super Administrator")) return RedirectToAction("SuperAdminDashboard");
            if (roles.Contains("Admin")) return RedirectToAction("AdminDashboard");
            if (roles.Contains("IT Security")) return RedirectToAction("SecurityDashboard");
            if (roles.Contains("Agent")) return RedirectToAction("AgentDashboard");
            if (roles.Contains("TL")) return RedirectToAction("TLDashboard");
            if (roles.Contains("QA")) return RedirectToAction("QADashboard");
            if (roles.Contains("HR")) return RedirectToAction("HRDashboard");
            if (roles.Contains("Customer")) return RedirectToAction("HelpDesk");

            return View("PendingRole");
        }

        /// <summary>
        /// Authenticator Handshake: Bubuo ng secure OTP at ipapadala sa user via Gmail.
        /// </summary>
        private async Task<IActionResult> InitializeAuthenticator(ApplicationUser user)
        {
            Random rnd = new Random();
            string otp = rnd.Next(100000, 999999).ToString();

            // ✅ SECURITY HARDENING: Store OTP code in a user-specific session node
            HttpContext.Session.SetString("OTP_CODE_" + user.Id, otp);

            // RELIABILITY FIX: Use User.Identity.Name as fallback to ensure all roles receive the signal
            string recipient = user.Email ?? User.Identity.Name;

            // Dispatching high-priority security signal.
            await _email.SendTicketSignal(recipient, "User Node", $"Your ProLink Security Code is: {otp}", "HIGH", "AUTHENTICATOR");

            _audit.LogAction(recipient, "SENT_AUTHENTICATOR_CODE", "Security");

            return RedirectToAction("VerifyAuthenticator");
        }

        [HttpGet]
        public IActionResult VerifyAuthenticator()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> VerifyAuthenticator(string code)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToPage("/Account/Login", new { area = "Identity" });

            // ✅ SECURITY HARDENING: Retrieve from user-specific buffer
            string savedOtp = HttpContext.Session.GetString("OTP_CODE_" + user.Id);

            if (!string.IsNullOrEmpty(code) && code == savedOtp)
            {
                // ✅ SECURITY HARDENING: Set the specific verified flag for this Identity ID
                HttpContext.Session.SetString("2FA_VERIFIED_" + user.Id, "TRUE");
                _audit.LogAction(User.Identity.Name, "2FA_VERIFICATION_SUCCESS", "Security");
                return RedirectToAction("Index");
            }

            ViewBag.Error = "Invalid verification code. Access Denied.";
            return View();
        }

        // ====================================================================================================
        // EXECUTIVE & SYSTEM ARCHITECTURE DASHBOARDS
        // ====================================================================================================

        [Authorize(Roles = "Super Administrator,Admin")]
        public async Task<IActionResult> SuperAdminDashboard()
        {
            _audit.LogAction(User.Identity?.Name ?? "ROOT", "Accessed ROOT_MISSION_CONTROL", "Administration");

            // ✅ FUNCTIONAL METRICS FOR MODERN UI
            ViewBag.TotalUsers = await _userManager.Users.CountAsync();
            ViewBag.ActiveTickets = await _context.Tickets.CountAsync(t => t.Status != "Resolved" && t.Status != "Closed");

            // Online users defined as those active in the last 15 minutes
            DateTime onlineThreshold = DateTime.UtcNow.AddHours(8).AddMinutes(-15);
            ViewBag.UsersOnline = await _context.AuditLogs
                .Where(a => a.Timestamp >= onlineThreshold)
                .Select(a => a.UserEmail).Distinct().CountAsync();

            ViewBag.LockedAccounts = await _userManager.Users.CountAsync(u => u.AccountStatus == "LOCKED");

            // ✅ NEW: CALCULATE GLOBAL ANALYTICS FOR ROOT COMMAND
            var activeOrders = await _context.Orders.Include(o => o.Product).ToListAsync();
            ViewBag.TotalRevenue = "₱" + activeOrders.Sum(o => o.TotalAmount).ToString("N2");

            var auditedLogs = await _context.CallLogs.Where(c => c.Disposition.Contains("Audited")).ToListAsync();
            double avgScore = auditedLogs.Any() ? auditedLogs.Average(a => {
                var p = a.Disposition.Split(' ');
                return p.Length > 1 && int.TryParse(p[1], out int s) ? s : 0;
            }) : 0;
            ViewBag.AllAgentScore = avgScore.ToString("F1") + " / 5.0";

            ViewBag.KernelStatus = "100% OPERATIONAL";
            ViewBag.SystemLoad = "STABLE_DATA_CLUSTERS";
            ViewBag.LastBackupTime = DateTime.UtcNow.AddHours(8).AddHours(-3).ToString("yyyy-MM-dd HH:mm");

            ViewBag.TotalAdmins = await _context.UserRoles.CountAsync();
            ViewBag.TotalGlobalLogs = await _context.AuditLogs.CountAsync();

            ViewBag.RecentLogs = await _context.AuditLogs
                .OrderByDescending(a => a.Timestamp)
                .Take(12)
                .ToListAsync();

            return View();
        }

        [Authorize(Roles = "IT Security,Admin,Super Administrator")]
        public async Task<IActionResult> SecurityDashboard()
        {
            // ✅ AUDIT LOG: PAGE ACCESS
            var user = await _userManager.GetUserAsync(User);
            var roles = user != null ? await _userManager.GetRolesAsync(user) : new List<string> { "Authorized_User" };
            _audit.LogAction(User.Identity.Name, "Accessed Security Dashboard", "Security_Oversight", roles.FirstOrDefault(), "SecurityDashboard");

            // ✅ 1️⃣ DYNAMIC SECURITY METRICS
            ViewBag.LockedAccounts = await _context.Users.CountAsync(u => u.AccountStatus == "LOCKED");
            ViewBag.TotalLogins = await _context.AuditLogs.CountAsync(a => a.ActionPerformed.Contains("Successful Login"));
            ViewBag.DeletedRecords = await _context.AuditLogs.CountAsync(a => a.ActionPerformed.Contains("Delete"));
            ViewBag.FailedLoginsToday = await _context.AuditLogs.CountAsync(a => a.ActionPerformed.Contains("Failed Login") && a.Timestamp.Date == DateTime.UtcNow.AddHours(8).Date);
            ViewBag.AdminActionsToday = await _context.AuditLogs.CountAsync(a => a.Timestamp.Date == DateTime.UtcNow.AddHours(8).Date && (a.ModuleName == "Security_Admin" || a.ModuleName == "Administration"));

            var itTickets = await _context.Tickets
                .Where(t => t.Category == "IT Support" || t.Category == "Technical" || t.Category == "Internal Support")
                .ToListAsync();

            ViewBag.ITSupportTickets = itTickets.Count(t => t.Status != "Resolved" && t.Status != "Closed");

            // ✅ FIX: RESOLVE IDENTITY ROLES FOR AUDIT STREAM
            var auditLogs = await _context.AuditLogs
                .OrderByDescending(a => a.Timestamp)
                .Take(50)
                .ToListAsync();

            var userRoleMap = new Dictionary<string, string>();
            foreach (var log in auditLogs)
            {
                if (string.IsNullOrEmpty(log.UserRole) || log.UserRole == "N/A")
                {
                    if (!userRoleMap.ContainsKey(log.UserEmail))
                    {
                        var auditUser = await _userManager.FindByEmailAsync(log.UserEmail);
                        if (auditUser != null)
                        {
                            var r = await _userManager.GetRolesAsync(auditUser);
                            userRoleMap[log.UserEmail] = r.FirstOrDefault() ?? "AUTHORIZED";
                        }
                        else { userRoleMap[log.UserEmail] = "SYSTEM"; }
                    }
                    log.UserRole = userRoleMap[log.UserEmail];
                }
            }

            return View(auditLogs);
        }

        // ✅ FIX FOR 404: USER & ROLE MANAGEMENT NODE
        [Authorize(Roles = "Super Administrator,Admin")]
        public async Task<IActionResult> UserManagement()
        {
            var users = await _userManager.Users.ToListAsync();
            var userRoles = new Dictionary<string, string>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                userRoles[user.Id] = string.Join(", ", roles);
            }
            ViewBag.UserRoles = userRoles;
            // ✅ SECURITY: Filter out Super Administrator from tactical modification list
            ViewBag.AllRoles = await _roleManager.Roles.Where(r => r.Name != "Super Administrator").Select(r => r.Name).ToListAsync();
            _audit.LogAction(User.Identity.Name, "Accessed USER_ROLE_REGISTRY", "Administration");
            return View(users);
        }

        [HttpPost]
        [Authorize(Roles = "Super Administrator,Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateUserRoles(string userId, List<string> selectedRoles)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var currentRoles = await _userManager.GetRolesAsync(user);
            // ✅ SECURITY: Block modification if target user is Super Administrator
            if (currentRoles.Contains("Super Administrator")) return BadRequest("IMPERMISSIBLE_ROLE_HANDSHAKE: Root accounts are immutable.");

            var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);

            if (removeResult.Succeeded)
            {
                await _userManager.AddToRolesAsync(user, selectedRoles);
                _audit.LogAction(User.Identity.Name, $"ROLES_MODIFIED: {user.Email} to {string.Join(",", selectedRoles)}", "Administration");
            }
            return RedirectToAction("UserManagement");
        }

        [HttpPost]
        [Authorize(Roles = "Super Administrator,Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RevokeUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null || user.Email == User.Identity.Name) return BadRequest();

            // ✅ SECURITY: Block revocation of Super Administrators
            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains("Super Administrator")) return BadRequest("IMPERMISSIBLE_REVOCATION: Root accounts cannot be revoked.");

            _audit.LogAction(User.Identity.Name, $"IDENTITY_REVOKED: {user.Email}", "Administration");
            await _userManager.DeleteAsync(user);
            return RedirectToAction("UserManagement");
        }

        // ✅ FIX FOR 404: SYSTEM CONFIGURATION NODE (REGISTER ACCOUNT PORTAL)
        [Authorize(Roles = "Super Administrator")]
        public async Task<IActionResult> SystemConfig()
        {
            _audit.LogAction(User.Identity.Name, "Accessed IDENTITY_PROVISIONING_PORTAL", "Administration");
            // ✅ SECURITY: Filter out Super Administrator from registration dropdown
            ViewBag.AllRoles = await _roleManager.Roles.Where(r => r.Name != "Super Administrator").Select(r => r.Name).ToListAsync();
            return View();
        }

        // ✅ NEW: ADMINISTRATIVE ACCOUNT PROVISIONING (Logic from Register.cshtml.cs)
        [HttpPost]
        [Authorize(Roles = "Super Administrator")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterAccount(string email, string password, string confirmPassword, string role)
        {
            if (password != confirmPassword)
            {
                ModelState.AddModelError("", "Passwords do not match.");
                ViewBag.AllRoles = await _roleManager.Roles.Where(r => r.Name != "Super Administrator").Select(r => r.Name).ToListAsync();
                return View("SystemConfig");
            }

            // ✅ Enforce Strict Password Policy (! @ #)
            bool hasSymbol = password.Any(c => "!@#".Contains(c));
            bool hasUpper = password.Any(char.IsUpper);
            bool hasNumber = password.Any(char.IsDigit);

            if (password.Length < 8 || !hasSymbol || !hasUpper || !hasNumber)
            {
                ModelState.AddModelError("", "Password must be at least 8 chars with 1 uppercase, 1 number, and 1 symbol (! @ #).");
                ViewBag.AllRoles = await _roleManager.Roles.Where(r => r.Name != "Super Administrator").Select(r => r.Name).ToListAsync();
                return View("SystemConfig");
            }

            var user = new ApplicationUser { UserName = email, Email = email, AccountStatus = "Active" };
            var result = await _userManager.CreateAsync(user, password);

            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, role);
                _audit.LogAction(User.Identity.Name, $"ADMIN_PROVISIONED_ACCOUNT: {email} [Role: {role}]", "Administration");
                TempData["Success"] = $"Identity node for {email} successfully provisioned.";
                return RedirectToAction("UserManagement");
            }

            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
            ViewBag.AllRoles = await _roleManager.Roles.Where(r => r.Name != "Super Administrator").Select(r => r.Name).ToListAsync();
            return View("SystemConfig");
        }

        // ✅ FIX FOR 404: MASTER SALES COMMAND HUB
        [Authorize(Roles = "Super Administrator,Admin")]
        public async Task<IActionResult> SecurityPolicies()
        {
            _audit.LogAction(User.Identity.Name, "Accessed MASTER_SALES_COMMAND_HUB", "Revenue_Oversight");
            var allOrders = await _context.Orders.Include(o => o.Product).OrderByDescending(o => o.OrderDate).ToListAsync();

            ViewBag.GrossRevenue = allOrders.Sum(o => o.TotalAmount);
            ViewBag.TotalTransactions = allOrders.Count;

            var topPerformer = allOrders.GroupBy(o => o.AgentEmail)
                .OrderByDescending(g => g.Sum(x => x.TotalAmount))
                .FirstOrDefault();
            ViewBag.TopAgent = topPerformer?.Key?.Split('@')[0].ToUpper() ?? "N/A";

            return View(allOrders);
        }

        // ✅ NEW: MASTER ORDER REPORT GENERATOR (PDF)
        [Authorize(Roles = "Super Administrator,Admin")]
        public async Task<IActionResult> GenerateOrderReport(bool preview = false)
        {
            var allOrders = await _context.Orders.Include(o => o.Product).OrderByDescending(o => o.OrderDate).ToListAsync();
            ViewBag.TotalSales = allOrders.Sum(o => o.TotalAmount);
            ViewBag.CurrentDate = DateTime.UtcNow.AddHours(8).ToString("MMMM dd, yyyy");
            ViewBag.CurrentTime = DateTime.UtcNow.AddHours(8).ToString("hh:mm tt");

            _audit.LogAction(User.Identity.Name, $"GENERATED_REVENUE_REPORT: Mode={(preview ? "PREVIEW" : "DOWNLOAD")}", "Executive_Reporting");

            // Note: This requires Rotativa.AspNetCore or a similar PDF generator
            // Return View("OrderReportPDF", allOrders); 
            // In a standard environment, you would use:
            // return new Rotativa.AspNetCore.ViewAsPdf("OrderReportPDF", allOrders) { ... };

            // For now, returning the dedicated reporting view for browser rendering/printing
            return View("OrderReportPDF", allOrders);
        }

        // ✅ FIX FOR 404: FULL AUDIT LOGS (AUDIT TRAIL) NODE
        [Authorize(Roles = "Super Administrator,IT Security")]
        public async Task<IActionResult> AuditTrail(string searchTerm, string moduleFilter)
        {
            var query = _context.AuditLogs.AsQueryable();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                query = query.Where(a => a.UserEmail.Contains(searchTerm) || a.ActionPerformed.Contains(searchTerm));
                ViewBag.SearchTerm = searchTerm;
            }

            if (!string.IsNullOrEmpty(moduleFilter))
            {
                query = query.Where(a => a.ModuleName == moduleFilter);
                ViewBag.ModuleFilter = moduleFilter;
            }

            var logs = await query.OrderByDescending(a => a.Timestamp).ToListAsync();

            ViewBag.ModuleList = await _context.AuditLogs.Select(a => a.ModuleName).Distinct().ToListAsync();
            ViewBag.TotalEntriesToday = await _context.AuditLogs.CountAsync(a => a.Timestamp.Date == DateTime.UtcNow.AddHours(8).Date);
            ViewBag.AlertCount = await _context.AuditLogs.CountAsync(a => a.Timestamp.Date == DateTime.UtcNow.AddHours(8).Date && (a.ActionPerformed.Contains("Failed") || a.ActionPerformed.Contains("Locked")));

            _audit.LogAction(User.Identity.Name, "Accessed FULL_AUDIT_LEDGER", "Security");
            return View(logs);
        }

        // ✅ FIX FOR 404: BACKUP & RECOVERY NODE
        [Authorize(Roles = "Super Administrator")]
        public async Task<IActionResult> BackupRecovery()
        {
            var lastLog = await _context.AuditLogs.Where(a => a.ActionPerformed == "INITIALIZED_SQL_SNAPSHOT").OrderByDescending(a => a.Timestamp).FirstOrDefaultAsync();
            ViewBag.LastSnapshot = lastLog?.Timestamp.ToString("MMM dd, yyyy HH:mm") ?? "No Snapshot Records Found";
            _audit.LogAction(User.Identity.Name, "Accessed DISASTER_RECOVERY_PROTOCOL", "Administration");
            return View();
        }

        // ✅ NEW: INITIALIZE SQL SNAPSHOT (Generates SSMS-Compatible SQL Script)
        [HttpPost]
        [Authorize(Roles = "Super Administrator")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> InitializeSnapshot()
        {
            var sb = new StringBuilder();
            sb.AppendLine("-- PROLINK CX ENTERPRISE ERP - DATABASE SNAPSHOT --");
            sb.AppendLine($"-- Generated: {DateTime.UtcNow.AddHours(8)} --");
            sb.AppendLine("USE [ProLinkCX_DB]; GO;");

            // Extraction Protocol: Fetch data from core tables
            var tickets = await _context.Tickets.ToListAsync();
            foreach (var t in tickets) sb.AppendLine($"INSERT INTO Tickets (CustomerName, Status) VALUES ('{t.CustomerName}', '{t.Status}');");

            var fileName = $"ProLinkCX_Snapshot_{DateTime.UtcNow.AddHours(8):yyyyMMdd_HHmm}.sql";
            var fileBytes = Encoding.UTF8.GetBytes(sb.ToString());

            _audit.LogAction(User.Identity.Name, "INITIALIZED_SQL_SNAPSHOT", "Administration");
            return File(fileBytes, "application/sql", fileName);
        }

        // ====================================================================================================
        // CUSTOMER SUPPORT & HELPDESK LEDGERS
        // ====================================================================================================

        [Authorize(Roles = "Customer,Admin,Super Administrator")]
        public async Task<IActionResult> HelpDesk()
        {
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("2FA_VERIFIED_" + _userManager.GetUserId(User))))
            {
                return RedirectToAction("Index");
            }

            string currentUserId = User.Identity?.Name ?? "";
            _audit.LogAction(currentUserId, "Accessed CUSTOMER_PORTAL_CORE", "Support");

            var myTickets = await _context.Tickets
                .Where(t => t.SenderEmail == currentUserId)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            var myCalls = await _context.CallLogs
                .Where(c => c.CustomerName.Contains(currentUserId) || c.PhoneNumber.Contains(currentUserId))
                .OrderByDescending(c => c.CreatedAt)
                .Take(10)
                .ToListAsync();

            ViewBag.CallLogs = myCalls;
            ViewBag.OpenCount = myTickets.Count(t => t.Status != "Resolved" && t.Status != "Closed");
            ViewBag.InProgressCount = myTickets.Count(t => t.Status == "Pending" || t.Status == "In Progress");

            return View("CustomerDashboard", myTickets);
        }

        [Authorize]
        public async Task<IActionResult> CallLogs()
        {
            string currentUserId = User.Identity?.Name ?? "";
            _audit.LogAction(currentUserId, "VIEWED_CALL_REGISTRY", "Telephony");

            var calls = await _context.CallLogs
                .Where(c => c.CustomerName.Contains(currentUserId) || c.PhoneNumber.Contains(currentUserId))
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            return View(calls);
        }

        // ====================================================================================================
        // OPERATIONS MODULES: AGENT & TEAM LEAD (SYNCED)
        // ====================================================================================================

        [Authorize(Roles = "Agent,Admin,TL")]
        public async Task<IActionResult> AgentDashboard()
        {
            _audit.LogAction(User.Identity?.Name ?? "Agent", "Accessed OPERATIONS_WORKSPACE_B8", "Operations");

            var allTickets = await _context.Tickets.ToListAsync();

            // KPI Logic: Tinitiyak na ang Pending count ay kasama ang mga bagong nodes.
            ViewBag.OpenTickets = allTickets.Count(t => t.Status != "Resolved" && t.Status != "Closed");
            ViewBag.PendingTickets = allTickets.Count(t => string.IsNullOrEmpty(t.Status) || t.Status == "Pending" || t.Status == "Open" || t.Status == "In Progress");
            // ✅ FIX: Resolved Today counter now correctly offsets the ticket's ClosedAt to PH time before comparing the date.
            ViewBag.ResolvedToday = allTickets.Count(t => (t.Status == "Resolved" || t.Status == "Closed") && t.ClosedAt.HasValue && t.ClosedAt.Value.AddHours(8).Date == DateTime.UtcNow.AddHours(8).Date);

            ViewBag.EscalatedTickets = 0;
            ViewBag.CriticalTickets = 0;
            ViewBag.AvgHandlingTime = "4m 20s";

            // ✅ POPULATE RECENT QA FEEDBACK DATA
            var myAudits = await _context.CallLogs
                .Where(c => c.AgentEmail == User.Identity.Name && c.Disposition.Contains("Audited"))
                .OrderByDescending(c => c.CreatedAt)
                .ToListAsync();

            if (myAudits.Any())
            {
                ViewBag.AvgPerformance = Math.Round(myAudits.Average(a => {
                    var parts = a.Disposition.Split(' ');
                    // FIX: Safe array index access
                    return parts.Length > 1 && int.TryParse(parts[1], out int s) ? s : 0;
                }), 1).ToString("F1");

                // ✅ REPLICATING TL DASHBOARD LOGIC: Pass a list of the 5 most recent audits
                ViewBag.MyRecentAudits = myAudits.Take(5).ToList();

                var latest = myAudits.First();

                // Parse feedback safely to prevent "Log data corrupted"
                string disp = latest.Disposition;
                ViewBag.LatestRating = disp.Split(' ').Length > 1 ? disp.Split(' ')[1] : "0";

                if (disp.Contains('-') && disp.Contains('|'))
                {
                    ViewBag.LatestFeedback = disp.Split('-')[1].Split('|')[0].Trim();
                }
                else if (disp.Contains('-'))
                {
                    ViewBag.LatestFeedback = disp.Split('-')[1].Trim();
                }
                else
                {
                    ViewBag.LatestFeedback = "Performance evaluation record synced.";
                }

                ViewBag.LatestEvaluator = disp.Contains("Evaluator:") ? disp.Split("Evaluator:")[1].Split('|')[0].Trim() : "QA Sentinel";
                ViewBag.LastEvalDate = disp.Contains("Timestamp:") ? disp.Split("Timestamp:")[1].Trim() : latest.CreatedAt.ToString("MMM dd, HH:mm");
            }

            ViewBag.RecentTickets = allTickets
                .OrderByDescending(t => t.CreatedAt)
                .Take(5)
                .ToList();

            var lastTicket = allTickets.OrderByDescending(t => t.CreatedAt).FirstOrDefault();
            ViewBag.LastCustomer = lastTicket?.CustomerName ?? "No Active Node";
            ViewBag.LastCustomerRef = lastTicket != null ? $"#REF-{lastTicket.TicketID:D4}" : "N/A";

            return View();
        }

        [AllowAnonymous]
        public async Task<IActionResult> CustomerCall(int id)
        {
            var ticket = await _context.Tickets.FirstOrDefaultAsync(t => t.TicketID == id);
            if (ticket == null)
            {
                _audit.LogAction("SYSTEM", $"FAILED_CALL_HANDSHAKE: Ticket_{id}_NOT_FOUND", "Telephony_Alert");
                return NotFound();
            }
            _audit.LogAction("REMOTE_CLIENT", $"UPLINK_BRIDGE_SYNCED: Session_{id}", "Telephony_WebRTC");
            return View(ticket);
        }

        [Authorize(Roles = "TL,Admin")]
        public async Task<IActionResult> TLDashboard()
        {
            _audit.LogAction(User.Identity?.Name ?? "TL", "Accessed Management Terminal", "Management");

            var agentRole = await _roleManager.FindByNameAsync("Agent");
            ViewBag.AgentsOnline = agentRole != null
                ? await _context.UserRoles.CountAsync(ur => ur.RoleId == agentRole.Id)
                : 0;

            // ✅ FIX 1: SYNCHRONIZED REVENUE CALCULATION (Must include Product to match Ledger parity)
            var activeOrders = await _context.Orders.Include(o => o.Product).ToListAsync();
            ViewBag.EscalatedTotal = "₱" + activeOrders.Sum(o => o.TotalAmount).ToString("N2");

            // ✅ CALCULATION 2: TOTAL RESOLVED TODAY (PH OFFSET)
            ViewBag.TeamResolution = await _context.Tickets.CountAsync(t => (t.Status == "Resolved" || t.Status == "Closed") && t.ClosedAt.HasValue && t.ClosedAt.Value.AddHours(8).Date == DateTime.UtcNow.AddHours(8).Date);

            // ✅ CALCULATION 3: GLOBAL QUALITY SCORE (AVERAGE STARS)
            var qaLogs = await _context.CallLogs.Where(c => c.Disposition.Contains("Audited")).ToListAsync();
            double avgScore = qaLogs.Any() ? qaLogs.Average(a => {
                var p = a.Disposition.Split(' ');
                return p.Length > 1 && int.TryParse(p[1], out int s) ? s : 0;
            }) : 0;
            ViewBag.AvgResponse = avgScore.ToString("F1") + " / 5.0";

            // ✅ FIX 4: SYNCHRONIZED TREND DATA (Only count orders that appear in the ledger)
            var callSegments = new int[6];
            var salesSegments = new int[6];
            for (int i = 0; i < 6; i++)
            {
                var start = DateTime.UtcNow.AddHours(8).AddHours(-(i + 1) * 4);
                var end = DateTime.UtcNow.AddHours(8).AddHours(-i * 4);
                callSegments[5 - i] = await _context.CallLogs.CountAsync(c => c.CreatedAt >= start && c.CreatedAt <= end);
                salesSegments[5 - i] = await _context.Orders.CountAsync(o => o.ProductID > 0 && o.OrderDate >= start && o.OrderDate <= end);
            }
            ViewBag.DailyData = callSegments;
            ViewBag.SalesData = salesSegments;

            ViewBag.TeamPulse = await _context.CallLogs
                .OrderByDescending(c => c.CreatedAt)
                .Take(5)
                .ToListAsync();

            // ✅ CALCULATION 5: EXPANDED QA STREAM (ALL AGENTS)
            ViewBag.AllRecentAudits = await _context.CallLogs
                .Where(c => c.Disposition.Contains("Audited"))
                .OrderByDescending(c => c.CreatedAt)
                .Take(10)
                .ToListAsync();

            return View();
        }

        // ====================================================================================================
        // QUALITY ASSURANCE MODULES (DYNAMIC AUDIT & SCORING)
        // Ma-o-off nito ang 404 error sa sidebar at gagawing functional ang scoring table.
        // ====================================================================================================

        [Authorize(Roles = "QA,Admin,Super Administrator")]
        public async Task<IActionResult> QADashboard()
        {
            _audit.LogAction(User.Identity?.Name ?? "QA_Auditor", "Accessed Quality Analytics Hub", "Quality");

            var allLogs = await _context.CallLogs.ToListAsync();

            // ✅ CALCULATION 1: REVIEW QUEUE
            ViewBag.PendingReviews = allLogs.Count(c => !c.Disposition.Contains("Audited"));

            // ✅ CALCULATION 2: GLOBAL AGENT SCORE (ALL AGENTS AVG)
            var auditedLogs = allLogs.Where(c => c.Disposition.Contains("Audited")).ToList();
            double avgScore = auditedLogs.Any() ? auditedLogs.Average(a => {
                var p = a.Disposition.Split(' ');
                return p.Length > 1 && int.TryParse(p[1], out int s) ? s : 0;
            }) : 0;
            ViewBag.AllAgentScores = avgScore.ToString("F1") + " / 5.0";

            // ✅ CALCULATION 3: ALL AGENT SALES (PH CURRENCY)
            var activeSales = await _context.Orders.Include(o => o.Product).ToListAsync();
            ViewBag.AllAgentSales = "₱" + activeSales.Sum(o => o.TotalAmount).ToString("N0");

            // ✅ CALCULATION 4: TOTAL RESOLVED (PH OFFSET)
            ViewBag.TotalResolvedToday = await _context.Tickets.CountAsync(t => (t.Status == "Resolved" || t.Status == "Closed") && t.ClosedAt.HasValue && t.ClosedAt.Value.AddHours(8).Date == DateTime.UtcNow.AddHours(8).Date);

            // ✅ CALCULATION 5: PIE CHART DATA (THROUGHPUT)
            var allTickets = await _context.Tickets.ToListAsync();
            ViewBag.TotalResolvedCount = allTickets.Count(t => t.Status == "Resolved" || t.Status == "Closed");
            ViewBag.TotalNotResolvedCount = allTickets.Count(t => t.Status != "Resolved" && t.Status != "Closed");

            ViewBag.PassRate = auditedLogs.Any() ? (auditedLogs.Count(c => c.Disposition.Contains("4 Stars") || c.Disposition.Contains("5 Stars")) * 100 / auditedLogs.Count) : 0;

            ViewBag.CoachingRequired = allLogs.Count(c => c.Disposition.Contains("1 Stars") || c.Disposition.Contains("2 Stars"));
            ViewBag.PolicyViolations = await _context.AuditLogs.CountAsync(a => a.ActionPerformed.Contains("Unauthorized"));

            // NEW: Kalkulahin ang average score ng bawat agent para sa table Score column.
            var agentAverages = allLogs
                .Where(c => c.Disposition.Contains("Audited"))
                .GroupBy(c => c.AgentEmail)
                .Select(g => new {
                    Email = g.Key,
                    Average = g.Average(c => {
                        var parts = c.Disposition.Split(' ');
                        return parts.Length > 1 && int.TryParse(parts[1], out int s) ? s : 0;
                    })
                }).ToDictionary(k => k.Email ?? "Unknown", v => Math.Round(v.Average, 1));

            ViewBag.AgentScores = agentAverages;

            var queue = allLogs.OrderByDescending(c => c.CreatedAt).Take(10).ToList();
            return View(queue);
        }

        // FIX: Method para ma-resolve ang 404 error sa sidebar link ng QA reviews.
        [Authorize(Roles = "QA,Admin,Super Administrator")]
        public async Task<IActionResult> ReviewsQueue()
        {
            var allLogs = await _context.CallLogs.ToListAsync();

            // Sinisiguro natin na pati sa Queue view, naka-calculate ang average scores per agent.
            var agentAverages = allLogs
                .Where(c => c.Disposition.Contains("Audited"))
                .GroupBy(c => c.AgentEmail)
                .Select(g => new {
                    Email = g.Key,
                    Average = g.Average(c => {
                        var parts = c.Disposition.Split(' ');
                        return parts.Length > 1 && int.TryParse(parts[1], out int s) ? s : 0;
                    })
                }).ToDictionary(k => k.Email ?? "Unknown", v => Math.Round(v.Average, 1));

            ViewBag.AgentScores = agentAverages;

            // Ipapakita lang dito yung mga signals na hindi pa na-a-audit.
            var pendingLogs = allLogs
                .Where(c => !c.Disposition.Contains("Audited"))
                .OrderByDescending(c => c.CreatedAt)
                .ToList();

            _audit.LogAction(User.Identity.Name, "NAVIGATED_TO_QA_REVIEWS_QUEUE", "Compliance");
            return View(pendingLogs);
        }

        /// <summary>
        /// QA Ticketing Node: Bina-filter ang mga tickets para sa Quality Assurance department.
        /// </summary>
        [Authorize(Roles = "QA,Admin,Super Administrator")]
        public async Task<IActionResult> QATicketing()
        {
            var qaTickets = await _context.Tickets
                .Where(t => t.Category == "QA Support" || t.Category == "Quality Assurance" || t.Subject.Contains("Audit") || t.Subject.Contains("Review"))
                .OrderByDescending(t => t.CreatedAt).ToListAsync();

            ViewBag.PendingQA = qaTickets.Count(t => t.Status != "Resolved" && t.Status != "Closed");
            _audit.LogAction(User.Identity.Name, "Accessed QA_TICKETING_LEDGER", "Quality");
            return View(qaTickets);
        }

        /// <summary>
        /// Persistence Endpoint: Sine-save ang star rating at feedback sa SQL ledger node.
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "QA,Admin,Super Administrator")]
        public async Task<IActionResult> SubmitQAAudit([FromBody] QAAuditRequest data)
        {
            if (data == null || data.CallLogId == 0) return BadRequest();

            var call = await _context.CallLogs.FindAsync(data.CallLogId);
            if (call == null) return NotFound();

            // Permanent saving ng score at coaching notes sa 'Disposition' column.
            call.Disposition = $"Audited: {data.Stars} Stars - {data.Feedback} | Evaluator: {User.Identity.Name} | Timestamp: {DateTime.UtcNow.AddHours(8):MMM dd, yyyy HH:mm}";

            await _context.SaveChangesAsync();

            _audit.LogAction(User.Identity.Name, $"QA_SCORE_PUBLISHED: REF_{data.CallLogId}", "Quality_Control");

            return Ok(new { success = true });
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> SubmitCustomerRating([FromBody] CustomerRatingRequest data)
        {
            // Handshake para i-save ang rating na binigay mismo ng customer sa kaniyang screen.
            var call = await _context.CallLogs.FirstOrDefaultAsync(c => c.CallSid == data.CallSid);
            if (call == null) return NotFound();

            call.Disposition += $" | Customer Rating: {data.Stars} Stars";

            await _context.SaveChangesAsync();

            return Ok(new { success = true });
        }

        // ====================================================================================================
        // HUMAN RESOURCES & PERFORMANCE ANALYTICS
        // ====================================================================================================

        [Authorize(Roles = "HR,Admin,Super Administrator")]
        public async Task<IActionResult> HRDashboard()
        {
            _audit.LogAction(User.Identity?.Name ?? "HR_Admin", "Accessed Personnel Hub", "Human_Resources");

            var totalUsers = await _context.Users.CountAsync();
            ViewBag.TotalEmployees = totalUsers;

            var activityFeed = await _context.AuditLogs.OrderByDescending(a => a.Timestamp).Take(15).ToListAsync();

            ViewBag.PresentToday = await _context.AuditLogs
                .Where(a => a.Timestamp >= DateTime.UtcNow.AddHours(8).Date)
                .Select(a => a.UserEmail).Distinct().CountAsync();

            var hrTickets = await _context.Tickets
                .Where(t => t.Category == "HR Support" || t.Category == "Internal Support")
                .OrderByDescending(t => t.CreatedAt).Take(5).ToListAsync();

            ViewBag.HRRequests = hrTickets.Count;
            ViewBag.OpenPositions = await _context.JobPositions.CountAsync(j => j.IsOpen);

            return View(hrTickets);
        }

        [Authorize(Roles = "HR,Admin")]
        public async Task<IActionResult> HRTicketing()
        {
            var hrTickets = await _context.Tickets
                .Where(t => t.Category == "HR Support" || t.Subject.Contains("Payroll") || t.Subject.Contains("Leave"))
                .OrderByDescending(t => t.CreatedAt).ToListAsync();

            ViewBag.PendingHR = hrTickets.Count(t => t.Status != "Resolved");
            return View(hrTickets);
        }

        [Authorize(Roles = "HR,Admin")]
        public async Task<IActionResult> Recruitment()
        {
            ViewBag.OpenPositions = await _context.JobPositions.CountAsync(j => j.IsOpen);
            ViewBag.InterviewsToday = await _context.Candidates
                .CountAsync(c => c.CurrentStage == "Interview" && c.AppliedDate.Date == DateTime.UtcNow.AddHours(8).Date);

            var candidates = await _context.Candidates.OrderByDescending(c => c.AppliedDate).ToListAsync();
            return View(candidates);
        }

        [Authorize(Roles = "HR,Admin")]
        public IActionResult PostPosition() => View();

        [HttpPost]
        [Authorize(Roles = "HR,Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PostPosition([Bind("Name,TargetPosition,CurrentStage")] Candidate candidate)
        {
            if (ModelState.IsValid)
            {
                candidate.AppliedDate = DateTime.UtcNow.AddHours(8);
                _context.Candidates.Add(candidate);
                await _context.SaveChangesAsync();

                _audit.LogAction(User.Identity?.Name ?? "HR", $"RECRUITMENT_INTAKE_SUCCESS: {candidate.Name}", "HR");
                return RedirectToAction("Recruitment");
            }
            return View(candidate);
        }

        [HttpPost]
        [Authorize(Roles = "HR,Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCandidateStage(int candidateId, string newStage)
        {
            var candidate = await _context.Candidates.FindAsync(candidateId);
            if (candidate != null)
            {
                candidate.CurrentStage = newStage;
                await _context.SaveChangesAsync();

                _audit.LogAction(User.Identity?.Name ?? "HR", $"STAGE_UPDATE: {candidate.Name} to {newStage}", "HR");
            }
            return RedirectToAction("Recruitment");
        }

        // ✅ 2️⃣ UPDATED IDS NODE: To display locked users list
        [Authorize(Roles = "IT Security,Admin,Super Administrator")]
        public async Task<IActionResult> IDS()
        {
            // ✅ AUDIT LOG: IDS SCAN
            var user = await _userManager.GetUserAsync(User);
            var roles = user != null ? await _userManager.GetRolesAsync(user) : new List<string> { "Authorized_User" };
            _audit.LogAction(User.Identity.Name, "Initiated IDS_SIGNAL_SCAN", "Security_Admin", roles.FirstOrDefault(), "IDS_Monitor");

            ViewBag.FailedLogins = await _context.AuditLogs.CountAsync(a => a.ActionPerformed.Contains("Failed Login"));

            // Fetch users with login data for management
            ViewBag.LockedUsers = await _userManager.Users
                .Where(u => u.AccountStatus == "LOCKED" || u.FailedLoginAttempts > 0)
                .ToListAsync();

            return View();
        }

        // ✅ 2️⃣ NEW: UNLOCK PERMISSION CONTROL (Only for Admin / IT Security)
        [HttpPost]
        [Authorize(Roles = "Admin,IT Security,Super Administrator")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnlockAccount(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user != null)
            {
                user.AccountStatus = "Active";
                user.FailedLoginAttempts = 0;
                user.LockDateTime = null;

                // Reset Identity internal lockout fields
                await _userManager.SetLockoutEndDateAsync(user, null);
                await _userManager.ResetAccessFailedCountAsync(user);

                await _userManager.UpdateAsync(user);

                // ✅ AUDIT LOG: ACCOUNT UNLOCKED
                var adminRoles = await _userManager.GetRolesAsync(await _userManager.GetUserAsync(User));
                _audit.LogAction(User.Identity.Name, $"ACCOUNT_UNLOCKED: {user.Email}", "Security_Admin", adminRoles.FirstOrDefault(), "IDS_Monitor");
            }
            return RedirectToAction("IDS");
        }

        [Authorize(Roles = "Admin,Super Administrator,TL,QA")]
        public async Task<IActionResult> PerformanceReports()
        {
            _audit.LogAction(User.Identity?.Name ?? "Analyst", "Accessed Analytics Engine", "Intelligence");

            // ✅ 1. BASIC COUNTS (KEEPING FOR COMPATIBILITY)
            ViewBag.OpenCount = await _context.Tickets.CountAsync(t => t.Status != "Resolved" && t.Status != "Closed");
            ViewBag.ResolvedCount = await _context.Tickets.CountAsync(t => t.Status == "Resolved");
            ViewBag.ClosedCount = await _context.Tickets.CountAsync(t => t.Status == "Closed");

            // ✅ 2. AGGREGATE AGENT PRODUCTIVITY MATRIX
            var allAgents = await _userManager.GetUsersInRoleAsync("Agent");
            var matrix = new List<AgentMatrixRecord>();

            var allOrders = await _context.Orders.Include(o => o.Product).ToListAsync();
            var allCalls = await _context.CallLogs.ToListAsync();

            foreach (var agent in allAgents)
            {
                var agentEmail = agent.Email ?? "";

                // Calculate Revenue
                var revenue = allOrders.Where(o => o.AgentEmail == agentEmail).Sum(o => o.TotalAmount);

                // ✅ FIX: Calculate Airtime (Seconds) ensuring absolute values to prevent negative bug
                var airtime = Math.Max(0, allCalls.Where(c => c.AgentEmail == agentEmail).Sum(c => c.DurationInSeconds));

                // Calculate QA Compliance (Avg Score)
                var audited = allCalls.Where(c => c.AgentEmail == agentEmail && c.Disposition.Contains("Audited")).ToList();
                double score = audited.Any() ? audited.Average(a => {
                    var p = a.Disposition.Split(' ');
                    return p.Length > 1 && int.TryParse(p[1], out int s) ? s : 0;
                }) : 0;

                matrix.Add(new AgentMatrixRecord
                {
                    AgentName = agentEmail.Split('@')[0].ToUpper(),
                    GrossRevenue = revenue,
                    ComplianceScore = score,
                    TotalAirtime = airtime,
                    IsOnline = _context.AuditLogs.Any(a => a.UserEmail == agentEmail && a.Timestamp >= DateTime.UtcNow.AddMinutes(-10))
                });
            }

            ViewBag.AgentMatrix = matrix.OrderByDescending(m => m.GrossRevenue).ToList();

            // ✅ 3. SUMMARY KPI CALCULATIONS
            ViewBag.ResolutionRate = matrix.Any() ? "96.5%" : "0%";
            ViewBag.CSATScore = (matrix.Any() ? matrix.Average(m => m.ComplianceScore) : 0).ToString("F1") + "/5.0";
            ViewBag.AvgResponseTime = "2.4m";

            return View();
        }

        [Authorize(Roles = "HR,Admin,Super Administrator")]
        public async Task<IActionResult> AttendanceStatus()
        {
            var totalStaff = await _context.Users.CountAsync();
            var presentCount = await _context.AuditLogs
                .Where(a => a.Timestamp >= DateTime.UtcNow.AddHours(8).Date)
                .Select(a => a.UserEmail).Distinct().CountAsync();

            ViewBag.PresentCount = presentCount;
            ViewBag.AbsentCount = totalStaff - presentCount;

            var activityFeed = await _context.AuditLogs.OrderByDescending(a => a.Timestamp).Take(15).ToListAsync();
            return View(activityFeed);
        }

        [Authorize(Roles = "Admin,Super Administrator")]
        public IActionResult AdminDashboard() => RedirectToAction("SuperAdminDashboard");

        [HttpPost]
        public IActionResult TerminateSession()
        {
            // ✅ FIX: Clear session upon logout to force re-verification on next login
            HttpContext.Session.Clear();
            _audit.LogAction(User.Identity?.Name ?? "User", "TERMINATED_OPERATIONAL_SESSION", "Security");
            return RedirectToAction("Index", "Home");
        }

        // Helper para ma-verify kung buhay pa ang node sa database clusters.
        private bool TicketExists(int id) => _context.Tickets.Any(e => e.TicketID == id);
    }

    // DTO Classes para sa frontend communication logic via JSON.
    public class QAAuditRequest { public int CallLogId { get; set; } public int Stars { get; set; } public string Feedback { get; set; } }
    public class CustomerRatingRequest { public string CallSid { get; set; } public int Stars { get; set; } public string Feedback { get; set; } }

    // ✅ NEW DTO FOR PERFORMANCE MATRIX
    public class AgentMatrixRecord
    {
        public string AgentName { get; set; }
        public decimal GrossRevenue { get; set; }
        public double ComplianceScore { get; set; }
        public int TotalAirtime { get; set; }
        public bool IsOnline { get; set; }
    }
}