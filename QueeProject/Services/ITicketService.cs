using QueeProject.Models.Entities;

namespace QueeProject.Services
{
    public interface ITicketService  
    {
        Task<Ticket> CreateTicketAsync(int serviceId, string? email = null);
        Task<Ticket?> GetTicketByTokenAsync(string token);
        Task<Ticket?> GetTicketByIdAsync(int id);
        Task<List<Ticket>> GetWaitingTicketsAsync(int serviceId);
        Task<int> GetPositionAsync(int ticketId);
        Task<int> GetEstimatedWaitTimeAsync(int ticketId);
        Task<bool> CancelTicketAsync(int ticketId);
        Task<Ticket?> CallNextTicketAsync(int counterId);
        Task<bool> CompleteTicketAsync(int ticketId);
        Task<bool> MarkAsAbsentAsync(int ticketId);
        Task<Ticket?> RecallTicketAsync(int ticketId, int counterId);
        Task<Ticket> CreateReservationAsync(
    int serviceId, string email, TimeSpan scheduledTime);
    }
}