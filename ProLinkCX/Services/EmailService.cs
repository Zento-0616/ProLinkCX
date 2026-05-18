using System.Net;
using System.Net.Mail;

namespace ProLinkCX.Services
{
    public class EmailService
    {
        private readonly IConfiguration _config;
        public EmailService(IConfiguration config) => _config = config;

        public async Task SendTicketSignal(string recipientEmail, string customer, string subject, string priority, string category)
        {
            var server = "smtp.gmail.com";
            var port = 587;
            var sender = _config["EmailSettings:SenderEmail"];
            var password = _config["EmailSettings:SenderPassword"];

            using var client = new SmtpClient(server, port)
            {
                Credentials = new NetworkCredential(sender, password),
                EnableSsl = true
            };

            var mail = new MailMessage(sender, recipientEmail)
            {
                Subject = $"🚨 [PROLINK-CX] {priority} UPLINK: {subject}",
                Body = $@"<h3>Tactical Ticket Notification</h3>
                         <hr/>
                         <b>Module:</b> {category}<br/>
                         <b>Customer Node:</b> {customer}<br/>
                         <b>Priority Level:</b> {priority}<br/>
                         <b>Timestamp:</b> {DateTime.Now:f}<br/>
                         <hr/>
                         <p>Please initialize the Workspace Console to manage this request.</p>",
                IsBodyHtml = true
            };

            await client.SendMailAsync(mail);
        }
    }
}