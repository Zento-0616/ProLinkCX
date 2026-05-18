using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ProLinkCX.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ProLinkCX.Services;

namespace ProLinkCX.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        private readonly EncryptionService _encryptionService;

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, EncryptionService encryptionService)
            : base(options)
        {
            _encryptionService = encryptionService;
        }

        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<CallLog> CallLogs { get; set; }
        public DbSet<Order> Orders { get; set; }
        // ✅ NEW: PRODUCT CATALOG LEDGER
        public DbSet<Product> Products { get; set; }

        public DbSet<AuditLog> AuditLogs { get; set; }

        public DbSet<ChatMessage> ChatMessages { get; set; }
        public DbSet<HelpDeskTicket> HelpDeskTickets { get; set; }

        public DbSet<Candidate> Candidates { get; set; }
        public DbSet<JobPosition> JobPositions { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            //  AES CONVERTER
            var encryptionConverter = new ValueConverter<string, string>(
                v => _encryptionService.Encrypt(v),
                v => _encryptionService.Decrypt(v));

            builder.Entity<Order>(entity =>
            {
                entity.Property(e => e.TotalAmount)
                      .HasColumnType("decimal(18,2)");
            });

            builder.Entity<AuditLog>()
                   .HasIndex(a => a.UserEmail);

            // Ensure custom user fields are handled correctly
            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(u => u.AccountStatus).HasMaxLength(20).HasDefaultValue("Active");
            });

            // APPLY ENCRYPTION TO SENSITIVE FIELDS
            builder.Entity<Ticket>().Property(t => t.Description).HasConversion(encryptionConverter);
            builder.Entity<Ticket>().Property(t => t.CustomerName).HasConversion(encryptionConverter);
            builder.Entity<ChatMessage>().Property(c => c.Message).HasConversion(encryptionConverter);
            builder.Entity<HelpDeskTicket>().Property(h => h.CustomerName).HasConversion(encryptionConverter);
        }
    }
}