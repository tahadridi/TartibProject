using System.ComponentModel.DataAnnotations;

namespace QueeProject.Models.Entities
{
    public class ServiceAlert
    {
        public int Id { get; set; }

        public int ServiceId { get; set; }
        public Service? Service { get; set; }

        // Optional counter related to this alert (for close requests)
        public int? CounterId { get; set; }
        // Whether an admin processed this alert
        public bool IsProcessed { get; set; } = false;
        // True = approved (close allowed), False = rejected, null = pending
        public bool? IsApproved { get; set; }

        public int? TicketId { get; set; }
        public Ticket? Ticket { get; set; }

        [Required]
        public string Message { get; set; } = string.Empty;

        public AlertType Type { get; set; } = AlertType.ClosedService;

        public bool IsRead { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Optional reference to the user who created the alert (agent)
        public string? CreatedByUserId { get; set; }
        public string? CreatedByName { get; set; }
    }

    public enum AlertType
    {
        ClosedService = 0,
        HighWait = 1,
        Absence = 2
        ,
        Reclamation = 3
    }
}