using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using QueeProject.Models.Entities;

namespace QueeProject.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // DbSets
        public DbSet<Service> Services { get; set; }
        public DbSet<Counter> Counters { get; set; }
        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<SystemSettings> SystemSettings { get; set; }
        public DbSet<Announcement> Announcements { get; set; }
        public DbSet<ServiceAlert> ServiceAlerts { get; set; }
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Service Configuration
            builder.Entity<Service>()
                .HasKey(s => s.Id);

            builder.Entity<Service>()
                .Property(s => s.Name)
                .IsRequired();

            builder.Entity<Service>()
                .Property(s => s.Prefix)
                .IsRequired();

            // Counter Configuration
            builder.Entity<Counter>()
                .HasKey(c => c.Id);

            builder.Entity<Counter>()
                .HasOne(c => c.Service)
                .WithMany(s => s.Counters)
                .HasForeignKey(c => c.ServiceId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Counter>()
                .HasOne(c => c.CurrentTicket)
                .WithMany()
                .HasForeignKey(c => c.CurrentTicketId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            // Ticket Configuration
            builder.Entity<Ticket>()
                .HasKey(t => t.Id);

            builder.Entity<Ticket>()
                .HasOne(t => t.Service)
                .WithMany(s => s.Tickets)
                .HasForeignKey(t => t.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Ticket>()
                .HasOne(t => t.Counter)
                .WithMany()
                .HasForeignKey(t => t.CounterId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired(false);

            // AuditLog Configuration
            builder.Entity<AuditLog>()
                .HasKey(a => a.Id);

            // SystemSettings Configuration
            builder.Entity<SystemSettings>()
                .HasKey(s => s.Id)
                .HasName("PK_SystemSettings");

            builder.Entity<SystemSettings>()
                .HasData(new SystemSettings
                {
                    Id = 1,
                    AbsenceDelayMinutes = 15,
                    ReservationTimeWindowHours = 24,
                    MaxReservationsPerDay = 100,
                    CreatedAt = new DateTime(2026, 3,17) 
                });
        }
    }
}