using Microsoft.EntityFrameworkCore;
using QueeProject.Data;
using QueeProject.Models.Entities;

namespace QueeProject.Services
{
    public class DailyResetService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<DailyResetService> _logger;

        public DailyResetService(
            IServiceProvider serviceProvider,
            ILogger<DailyResetService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                // Calculer le temps restant jusqu'à minuit
                var now = DateTime.Now;
                var nextMidnight = DateTime.Today.AddDays(1);
                var delay = nextMidnight - now;

                _logger.LogInformation(
                    "⏰ Prochain reset dans {h}h {m}min",
                    (int)delay.TotalHours,
                    delay.Minutes);

                // Attendre jusqu'à minuit
                await Task.Delay(delay, stoppingToken);

                // Lancer le reset
                await ResetAsync();
            }
        }

        private async Task ResetAsync()
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                // 1. Annuler (ne pas supprimer) tous les tickets en attente de la veille
                var oldWaiting = await context.Tickets
                    .Where(t => t.Status == TicketStatus.Waiting
                             && t.CreatedAt.Date < DateTime.Today)
                    .ToListAsync();

                foreach (var t in oldWaiting)
                    t.Status = TicketStatus.Cancelled;

                var oldIds = oldWaiting.Select(t => t.Id).ToList();

                // 2. Remettre les guichets à zéro si leur ticket courant est ancien
                var counters = await context.Counters
                    .Where(c => c.CurrentTicketId != null && oldIds.Contains(c.CurrentTicketId.Value))
                    .ToListAsync();

                foreach (var c in counters)
                {
                    c.CurrentTicketId = null;
                    c.IsOpen = false;
                }

                await context.SaveChangesAsync();

                _logger.LogInformation(
                    "✅ Reset minuit OK — {count} tickets annulés, {counters} guichets réinitialisés",
                    oldWaiting.Count, counters.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Erreur reset minuit");
            }
        }
    }
}