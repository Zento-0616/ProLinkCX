using Microsoft.AspNetCore.Mvc;
using ProLinkCX.Services;
using ProLinkCX.Data;
using ProLinkCX.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using ProLinkCX.Hubs;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace ProLinkCX.Controllers
{
    /// <summary>
    /// VOICE CONTROL CENTER - MISSION CRITICAL
    /// Dito pino-process ang WebRTC signaling at call logging persistence.
    /// Huwag baguhin ang logic dito para hindi maputol ang tawag ng agent.
    /// </summary>
    [Authorize]
    public class VoiceController : Controller
    {
        private readonly AuditService _audit;
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<NotificationHub> _hub;

        public VoiceController(
            AuditService audit,
            ApplicationDbContext context,
            IHubContext<NotificationHub> hub)
        {
            _audit = audit;
            _context = context;
            _hub = hub;
        }

        /// <summary>
        /// InitiateOutbound: Bubuo ng session SID at tatawag sa customer node.
        /// Gumagamit ito ng SignalR para "gisingin" ang customer page.
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "Agent,TL,Admin,Super Administrator")]
        public async Task<IActionResult> InitiateOutbound(string to)
        {
            if (string.IsNullOrWhiteSpace(to))
                return Json(new { success = false, message = "INVALID_TARGET_NODE" });

            try
            {
                if (!int.TryParse(to, out int ticketId))
                    return Json(new { success = false, message = "INVALID_NODE_ID" });

                var ticket = await _context.Tickets
                    .FirstOrDefaultAsync(t => t.TicketID == ticketId);

                if (ticket == null || string.IsNullOrEmpty(ticket.SenderEmail))
                    return Json(new { success = false, message = "NODE_NOT_FOUND" });

                // Bubuo ng unique Virtual SID para sa secure tracking.
                string virtualSid = "WRTC-" + Guid.NewGuid()
                    .ToString("N")
                    .Substring(0, 14)
                    .ToUpper();

                string agentEmail = User.Identity?.Name ?? "Unknown";
                string agentName = agentEmail.Contains("@")
                    ? agentEmail.Split('@')[0]
                    : agentEmail;

                var newLog = new CallLog
                {
                    AgentEmail = agentEmail,
                    AgentName = agentName,
                    CustomerName = ticket.CustomerName,
                    PhoneNumber = ticket.TicketID.ToString(),
                    Direction = "WebRTC Outbound",
                    Disposition = "Dialing",
                    CallSid = virtualSid,
                    CreatedAt = DateTime.UtcNow
                };

                _context.CallLogs.Add(newLog);
                await _context.SaveChangesAsync();

                var callSignal = new
                {
                    from = agentEmail,
                    sid = virtualSid,
                    ticketId = ticketId,
                    mode = "VOICE_ONLY"
                };

                // ✅ TRIPLE UPLINK DELIVERY: Ensures signal reaches customer regardless of active view
                string targetNode = ticket.SenderEmail.Trim().ToLower();

                // 1. Target by specific SignalR User ID (Ensure lowercase comparison)
                await _hub.Clients.User(targetNode).SendAsync("IncomingWebRTCCall", callSignal);

                // 2. Target by persistent Node Group
                await _hub.Clients.Group("node:" + targetNode).SendAsync("IncomingWebRTCCall", callSignal);

                // 3. Target by active Ticket Group
                await _hub.Clients.Group("ticket-" + ticketId).SendAsync("IncomingWebRTCCall", callSignal);

                _audit.LogAction(
                    agentEmail,
                    $"WEBRTC_INIT: NODE {ticketId} | TARGET: {targetNode} | SID {virtualSid}",
                    "Telephony_WebRTC");

                return Json(new { success = true, sid = virtualSid });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "INIT_ERROR: " + ex.Message });
            }
        }

        // ✅ NEW: INITIATE INTEGRATED VIDEO HANDSHAKE (PEERJS MODE)
        [HttpPost]
        [Authorize(Roles = "Agent,TL,Admin,Super Administrator")]
        public async Task<IActionResult> InitiateVideoOutbound(string to)
        {
            if (string.IsNullOrWhiteSpace(to)) return Json(new { success = false });

            int ticketId = int.Parse(to);
            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null) return Json(new { success = false });

            string agentEmail = User.Identity?.Name ?? "Unknown";

            var videoSignal = new
            {
                from = agentEmail,
                ticketId = ticketId,
                mode = "VIDEO_UPLINK"
            };

            string targetNode = ticket.SenderEmail.Trim().ToLower();
            await _hub.Clients.Group("node:" + targetNode).SendAsync("IncomingVideoCall", videoSignal);
            await _hub.Clients.Group("ticket-" + ticketId).SendAsync("IncomingVideoCall", videoSignal);

            _audit.LogAction(agentEmail, $"VIDEO_UPLINK_INIT: Ticket #{ticketId}", "Telephony_Video");

            return Json(new { success = true });
        }

        /// <summary>
        /// EndCall: Ina-update ang call duration at final status pagkatapos ng interaction.
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> EndCall(string sid, int? duration, string disposition)
        {
            if (string.IsNullOrWhiteSpace(sid))
                return Json(new { success = false, message = "NO_SESSION_ID" });

            try
            {
                var call = await _context.CallLogs
                    .FirstOrDefaultAsync(c => c.CallSid == sid);

                if (call != null)
                {
                    call.Disposition = string.IsNullOrEmpty(disposition) ? "Call Ended" : disposition;
                    call.EndTime = DateTime.UtcNow;

                    if (duration.HasValue && duration.Value > 0)
                    {
                        call.DurationInSeconds = duration.Value;
                    }
                    else if (call.StartTime.HasValue)
                    {
                        call.DurationInSeconds = Math.Abs((int)(call.EndTime.Value - call.StartTime.Value).TotalSeconds);
                    }
                    else
                    {
                        call.DurationInSeconds = Math.Abs((int)(DateTime.UtcNow - call.CreatedAt).TotalSeconds);
                    }

                    await _context.SaveChangesAsync();

                    // ✅ SYNCHRONIZE DISCONNECT: Inform the ticket group to terminate audio
                    if (!string.IsNullOrEmpty(call.PhoneNumber))
                    {
                        await _hub.Clients.Group("ticket-" + call.PhoneNumber).SendAsync("ReceiveHangupSignal");
                    }
                }

                string currentUser = User.Identity?.Name ?? "System";
                _audit.LogAction(
                    currentUser,
                    $"WEBRTC_END: {sid} | DUR: {call?.DurationInSeconds}s",
                    "Telephony_WebRTC");

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "END_ERROR: " + ex.Message });
            }
        }

        [HttpGet]
        public IActionResult CheckGatewayStatus()
        {
            return Ok(new { status = "OPERATIONAL", protocol = "WebRTC", version = "13.0 ENTERPRISE", timestamp = DateTime.UtcNow });
        }
    }
}