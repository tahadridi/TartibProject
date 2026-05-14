namespace QueeProject.Services
{
    public interface IEmailService
    {
        Task SendTicketConfirmationAsync(
            string email, string ticketNumber,
            int position, int estimatedTime, string? qrImage);

        Task SendTurnNotificationAsync(
            string email, string ticketNumber,
            string counterName);

        Task SendAbsentNotificationAsync(string email, string ticketNumber);
    }
}