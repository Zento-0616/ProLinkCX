using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using ProLinkCX.Data;
using ProLinkCX.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.SignalR;
using ProLinkCX.Hubs;
using System.Diagnostics;
using MimeKit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System.Threading;
using System.Threading.Tasks;
using System;
using System.Linq;
using System.IO;

namespace ProLinkCX.Services
{
  
    public class EmailReceiverService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IConfiguration _config;
        private readonly string _logPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "imap_debug.txt");

        public EmailReceiverService(IServiceProvider serviceProvider, IConfiguration config)
        {
            _serviceProvider = serviceProvider;
            _config = config;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            LogToFile("KERNEL_BOOT: Email Receiver Service Initialized.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CheckForNewEmails();
                }
                catch (Exception ex)
                {
                    LogToFile($"LOOP_ERROR: {ex.Message}");
                }

                await Task.Delay(60000, stoppingToken);
            }
        }

        private async Task CheckForNewEmails()
        {
            using var scope = _serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var audit = scope.ServiceProvider.GetRequiredService<AuditService>();
            var hubContext = scope.ServiceProvider.GetRequiredService<IHubContext<NotificationHub>>();

            try
            {
                using var client = new ImapClient();

                client.ServerCertificateValidationCallback = (s, c, h, e) => true;

                await client.ConnectAsync("imap.gmail.com", 993, SecureSocketOptions.SslOnConnect);

                await client.AuthenticateAsync(
                    _config["EmailSettings:SenderEmail"],
                    _config["EmailSettings:SenderPassword"]
                );

                await client.Inbox.OpenAsync(FolderAccess.ReadWrite);

                var uids = await client.Inbox.SearchAsync(SearchQuery.NotSeen);

                if (uids.Count > 0)
                {
                    LogToFile($"SIGNAL_DETECTED: Found {uids.Count} new packets.");
                }

                foreach (var uid in uids)
                {
                    var message = await client.Inbox.GetMessageAsync(uid);
                    var senderEmail = message.From.Mailboxes.FirstOrDefault()?.Address ?? "anonymous@node.com";

                    var newTicket = new Ticket
                    {
                        CustomerName = message.From.ToString(),
                        Subject = message.Subject ?? "INBOUND_SIGNAL",
                        Description = message.TextBody ?? "No plain text payload detected.",
                        Status = "Open",
                        Priority = "Medium",
                        Category = "Inbound Email",
                        SenderEmail = senderEmail,
                        CreatedAt = DateTime.Now
                    };

                    context.Tickets.Add(newTicket);
                    await context.SaveChangesAsync();

                    audit.LogAction("SYSTEM", $"UPLINK_SUCCESS: {senderEmail}", "Operations");

                    await hubContext.Clients.All.SendAsync("ReceiveNotice", $"SIGNAL: {senderEmail}");

                    await client.Inbox.AddFlagsAsync(uid, MessageFlags.Seen, true);
                }

                await client.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                LogToFile($"HANDSHAKE_FAILURE: {ex.Message}");

                try
                {
                    audit.LogAction("SYSTEM", $"IMAP_CRITICAL: {ex.Message}", "Errors");
                }
                catch { }
            }
        }

        private void LogToFile(string message)
        {
            try
            {
                string logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {message}{Environment.NewLine}";
                File.AppendAllText(_logPath, logEntry);
            }
            catch { }
        }
    }
}