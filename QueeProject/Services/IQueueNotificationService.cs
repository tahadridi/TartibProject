namespace QueeProject.Services
{
    public interface IQueueNotificationService
    {
        Task NotifyTicketCalled(int ticketId, string token, string ticketNumber, string counterName);
        Task NotifyQueueUpdated(int serviceId);
        Task NotifyTicketAbsent(string token);
        Task NotifyTicketCompleted(string token);
        Task NotifyTicketCancelled(string token);
        Task NotifyAdminAlert(string message, int serviceId);
        Task NotifyAnnouncementsUpdated();
        Task NotifyUserReload(string userId);
    }
}