using Microsoft.AspNetCore.SignalR;
using QueeProject.Hubs;
using QueeProject.Services;


namespace QueeProject.Services
{
    public class QueueNotificationService : IQueueNotificationService
    {
        private readonly IHubContext<QueeHub> _hub;

        public QueueNotificationService(IHubContext<QueeHub> hub)
        {
            _hub = hub;
        }

        // Notifier le client que c'est son tour
        public async Task NotifyTicketCalled(int ticketId, string token, string ticketNumber, string counterName)
        {
            await _hub.Clients.Group($"ticket_{token}")
                .SendAsync("TicketCalled", new
                {
                    ticketId,
                    ticketNumber,
                    counterName,
                    message = $"C'est votre tour ! Rendez-vous au {counterName}"
                });
        }
        public async Task NotifyAdminAlert(string message, int serviceId)
        {
            await _hub.Clients.Group("admins")
                .SendAsync("NewAlert", new { message, serviceId });
        }
        public async Task NotifyTicketAbsent(string token)
        {
            await _hub.Clients.Group($"ticket_{token}")
                .SendAsync("TicketAbsent");
        }
        public async Task NotifyTicketCompleted(string token)
        {
            await _hub.Clients.Group($"ticket_{token}")
                .SendAsync("TicketCompleted");
        }

        public async Task NotifyTicketCancelled(string token)
        {
            await _hub.Clients.Group($"ticket_{token}")
                .SendAsync("TicketCancelled");
        }
        public async Task NotifyAnnouncementsUpdated()
        {
            await _hub.Clients.All.SendAsync("AnnouncementsUpdated");
        }
        public async Task NotifyUserReload(string userId)
        {
            await _hub.Clients.Group($"user_{userId}")
                .SendAsync("ForceReload");
        }
        // Notifier tous les clients d'un service que la file a changé
        public async Task NotifyQueueUpdated(int serviceId)
        {
            await _hub.Clients.Group($"service_{serviceId}")
                .SendAsync("QueueUpdated", new { serviceId });

            await _hub.Clients.Group($"counter_{serviceId}")
                .SendAsync("QueueUpdated", new { serviceId });
        }
    }
}