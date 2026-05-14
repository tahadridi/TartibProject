using QueeProject.Models.Entities;

namespace QueeProject.Models.Entities
{
    public class Ticket
    {
        public int Id { get; set; }
        public string TicketNumber { get; set; } = string.Empty;
        public string QRCode { get; set; } = string.Empty;
        public string UniqueToken { get; set; } = Guid.NewGuid().ToString("N");
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? CalledAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public TicketStatus Status { get; set; } = TicketStatus.Waiting;
        public int Position { get; set; }
        public string? Email { get; set; }
        public TimeSpan? ScheduledTime { get; set; }
        // True si c'est une réservation à distance
        public bool IsReservation { get; set; } = false;
        // Relations
        public int ServiceId { get; set; }
        public Service? Service { get; set; }
        public int? CounterId { get; set; }
        public Counter? Counter { get; set; }
    }

    public enum TicketStatus
    {
        Waiting = 0,
        Called = 1,
        InProgress = 2,
        Completed = 3,
        Cancelled = 4,
        Absent = 5
    }

}
