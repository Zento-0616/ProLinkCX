using Microsoft.AspNetCore.SignalR;
using ProLinkCX.Data;
using ProLinkCX.Models;
using Microsoft.AspNetCore.Authorization;
using System;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Collections.Concurrent;
using System.Linq; // REQUIRED FOR .First() AND .IsEmpty LOGIC

namespace ProLinkCX.Hubs
{
    /// <summary>
    /// PROLINK CX - MISSION CRITICAL SIGNALING HUB
    /// Status: KERNEL_ACTIVE
    /// Nagsisilbing utak ng real-time communication para sa Calls at Hub Messages.
    /// Huwag babaguhin ang logic ng 'user:' groups para hindi mawala ang connection ng customer.
    /// </summary>
    [Authorize]
    public class NotificationHub : Hub
    {
        private readonly ApplicationDbContext _context;

        // Dictionary para i-track ang active agent nodes para sa inbound call routing logic.
        private static readonly ConcurrentDictionary<string, string> OnlineAgents = new ConcurrentDictionary<string, string>();

        // ✅ NEW: Global Presence Ledger
        private static readonly ConcurrentDictionary<string, byte> OnlineNodes = new ConcurrentDictionary<string, byte>();

        public NotificationHub(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// OnConnected: Handshake protocol tuwing mag-o-open ang browser.
        /// Isinasali ang user sa private email group para sa 100% reliability ng DMs at Calls.
        /// </summary>
        public override async Task OnConnectedAsync()
        {
            string? userEmail = Context.User?.Identity?.Name;
            if (!string.IsNullOrEmpty(userEmail))
            {
                string sanitizedEmail = userEmail.Trim().ToLower();

                // Automatic join sa group based sa Email address (Normalized to Lowercase for delivery reliability).
                await Groups.AddToGroupAsync(Context.ConnectionId, "user:" + sanitizedEmail);

                // ✅ Identity group for reliable call signaling (Normalized for case-insensitive matching)
                await Groups.AddToGroupAsync(Context.ConnectionId, "node:" + sanitizedEmail);

                // Departmental synchronization base sa role.
                if (Context.User.IsInRole("Agent")) await Groups.AddToGroupAsync(Context.ConnectionId, "Agent Hub");
                if (Context.User.IsInRole("TL")) await Groups.AddToGroupAsync(Context.ConnectionId, "TL Hub");

                // ✅ Update Presence Tracking
                OnlineNodes.TryAdd(sanitizedEmail, 0);
                await Clients.All.SendAsync("UserPresenceChanged", sanitizedEmail, true);

                Debug.WriteLine($"[KERNEL_AUTH]: Connection {Context.ConnectionId} joined node:{sanitizedEmail}");
            }
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            string? user = Context.User?.Identity?.Name;
            if (!string.IsNullOrEmpty(user))
            {
                string sanitizedEmail = user.Trim().ToLower();
                OnlineAgents.TryRemove(user, out _);

                // ✅ Update Presence Tracking
                OnlineNodes.TryRemove(sanitizedEmail, out _);
                await Clients.All.SendAsync("UserPresenceChanged", sanitizedEmail, false);
            }
            await base.OnDisconnectedAsync(exception);
        }

        public async Task JoinChat(string channel)
        {
            if (!string.IsNullOrEmpty(channel) && !channel.Contains("@"))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, channel);
            }
        }

        // ✅ NEW: Presence Sync on Dashboard Load
        public async Task GetInitialPresence()
        {
            await Clients.Caller.SendAsync("BulkPresenceUpdate", OnlineNodes.Keys.ToList());
        }

        // ==================================================================================
        // WEBRTC SIGNALING NODES (THE HEART OF THE SYSTEM)
        // ==================================================================================

        /// <summary>
        /// JoinTicketGroup: Dito pilit na isinasali ang Customer Node.
        /// Kung hindi ito gagana, hindi matatanggap ng Customer ang 'IncomingWebRTCCall' signal.
        /// </summary>
        public async Task JoinTicketGroup(string ticketId)
        {
            if (string.IsNullOrEmpty(ticketId)) return;
            string groupName = "ticket-" + ticketId.Trim();
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

            Debug.WriteLine($"[KERNEL_SYNC]: Node joined calling group {groupName}");
        }

        public async Task LeaveTicketGroup(string ticketId)
        {
            if (string.IsNullOrEmpty(ticketId)) return;
            string groupName = "ticket-" + ticketId.Trim();
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
        }

        // ✅ NEW: SYNCHRONIZED TERMINATION SIGNAL
        public async Task EndCallSignal(string ticketId)
        {
            if (string.IsNullOrEmpty(ticketId)) return;
            string groupName = "ticket-" + ticketId.Trim();
            await Clients.Group(groupName).SendAsync("ReceiveHangupSignal");
        }

        // ✅ NEW: TIMER SYNCHRONIZATION HANDSHAKE
        public async Task NotifyCallAccepted(string ticketId)
        {
            if (string.IsNullOrEmpty(ticketId)) return;

            // ✅ Update Call Status in SQL Ledger to track actual answer event
            try
            {
                var call = _context.CallLogs
                    .Where(c => c.PhoneNumber == ticketId && (c.Disposition == "Ringing" || c.Disposition == "Dialing"))
                    .OrderByDescending(c => c.CreatedAt)
                    .FirstOrDefault();

                if (call != null)
                {
                    call.Disposition = "Connected";
                    call.StartTime = DateTime.UtcNow;
                    _context.SaveChanges();
                }
            }
            catch (Exception ex) { Debug.WriteLine($"[HUB_SYNC_ERR]: {ex.Message}"); }

            string groupName = "ticket-" + ticketId.Trim();
            await Clients.Group(groupName).SendAsync("CallAccepted");
        }

        /// <summary>
        /// SendInternalMessage: Pino-process ang delivery ng PMs at Hub Broadcasts.
        /// </summary>
        public async Task SendInternalMessage(string user, string channel, string message)
        {
            try
            {
                string senderEmail = Context.User?.Identity?.Name ?? "Unknown_Node";
                bool isPrivate = channel.Contains("@");

                var chat = new ChatMessage
                {
                    SenderEmail = senderEmail,
                    Message = message,
                    IsDirectMessage = isPrivate,
                    ReceiverEmail = isPrivate ? channel : null,
                    ReceiverRole = isPrivate ? null : channel,
                    Timestamp = DateTime.UtcNow
                };

                _context.ChatMessages.Add(chat);
                await _context.SaveChangesAsync();

                if (isPrivate)
                {
                    // ✅ CRITICAL FIX: Normalize target groups to Lowercase to match OnConnectedAsync registrations
                    string targetChannel = channel.Trim().ToLower();
                    string sourceSender = senderEmail.Trim().ToLower();

                    await Clients.Group("user:" + targetChannel).SendAsync("ReceiveChatMessage", senderEmail, channel, message);
                    await Clients.Group("user:" + sourceSender).SendAsync("ReceiveChatMessage", senderEmail, channel, message);
                }
                else
                {
                    await Clients.Group(channel).SendAsync("ReceiveChatMessage", senderEmail, channel, message);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[HUB_FAULT]: {ex.Message}");
                throw new HubException("Signal persistence failed in SQL ledger.");
            }
        }

        /// <summary>
        /// SendBroadcast: Ginagamit para sa AUTOMATED Achievement Pulse.
        /// </summary>
        public async Task SendBroadcast(string message)
        {
            bool isAuthorized =
                Context.User.IsInRole("TL") ||
                Context.User.IsInRole("Admin") ||
                Context.User.IsInRole("Super Administrator") ||
                Context.User.Identity.Name == "SYSTEM";

            if (!isAuthorized) throw new HubException("AUTH_FAILURE");

            string senderEmail = Context.User?.Identity?.Name ?? "Command";
            string tlName = senderEmail.Contains("@") ? senderEmail.Split('@')[0] : senderEmail;

            await Clients.All.SendAsync("ReceiveBroadcast", tlName, message);
        }

        public Task RegisterAgent(string agentPeerId)
        {
            if (Context.User.IsInRole("Agent") || Context.User.IsInRole("TL"))
            {
                string? email = Context.User?.Identity?.Name;
                if (!string.IsNullOrEmpty(email)) OnlineAgents[email] = agentPeerId;
            }
            return Task.CompletedTask;
        }

        /// <summary>
        /// RequestSupportCall: Inbound routing mula sa Customer patungo sa available Agent.
        /// </summary>
        public async Task RequestSupportCall(string customerPeerId)
        {
            if (OnlineAgents.IsEmpty)
            {
                await Clients.Caller.SendAsync("NoAgentAvailable");
                return;
            }

            var agent = OnlineAgents.FirstOrDefault();
            if (agent.Key != null)
            {
                await Clients.Caller.SendAsync("AgentAssigned", agent.Value);
                // Gagamit ng 'user:' prefix para sigurado na matatanggap ng Agent ang signal.
                await Clients.Group("user:" + agent.Key.ToLower()).SendAsync("ReceiveIncomingCall", customerPeerId, "Customer_Uplink");
            }
        }

        public async Task SendNotification(string message)
        {
            await Clients.All.SendAsync("ReceiveMessage", "SYSTEM_CORE", message);
        }
    }
}