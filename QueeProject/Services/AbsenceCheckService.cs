using Microsoft.EntityFrameworkCore;
using QueeProject.Data;
using QueeProject.Models.Entities;
using Microsoft.AspNetCore.SignalR;
using QueeProject.Hubs;
namespace QueeProject.Services
{
    public class AbsenceCheckService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<AbsenceCheckService> _logger;

        // Délai de grâce : 2 minutes
        private const int GraceMinutes = 5;

        public AbsenceCheckService(
            IServiceProvider serviceProvider,
            ILogger<AbsenceCheckService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                // Vérifier toutes les 30 secondes
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
                await CheckAbsentTicketsAsync();
            }
        }

        private async Task CheckAbsentTicketsAsync()
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();
               var hubContext = scope.ServiceProvider.GetRequiredService<IHubContext<QueeProject.Hubs.QueeHub>>();

                var graceLimit = DateTime.Now.AddMinutes(-GraceMinutes);

                // Tickets appelés depuis plus de 2 minutes sans être traités
                var absentTickets = await context.Tickets
                    .Where(t => t.Status == TicketStatus.Called
                             && t.CalledAt.HasValue
                             && t.CalledAt.Value <= graceLimit)
                    .ToListAsync();

                foreach (var ticket in absentTickets)
                {
                    ticket.Status = TicketStatus.Absent;
                    _logger.LogInformation(
                        "Ticket {num} marqué absent (délai dépassé)", ticket.TicketNumber);
                }

                if (absentTickets.Any())
                {
                    await context.SaveChangesAsync();

                    // Send absent email notifications (fire-and-forget)
                    try
                    {
                        var emailService = scope.ServiceProvider.GetService<IEmailService>();
                        if (emailService != null)
                        {
                            foreach (var t in absentTickets)
                            {
                                if (!string.IsNullOrEmpty(t.Email))
                                    _ = emailService.SendAbsentNotificationAsync(t.Email, t.TicketNumber);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Erreur envoi emails d'absence");
                    }

                    // Notifier SignalR pour mettre à jour les dashboards
                    var serviceIds = absentTickets
                        .Select(t => t.ServiceId)
                        .Distinct();

                    foreach (var serviceId in serviceIds)
                        await hubContext.Clients
                            .Group($"service_{serviceId}")
                            .SendAsync("QueueUpdated", new { serviceId });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur vérification absences");
            }
        }
    }
}