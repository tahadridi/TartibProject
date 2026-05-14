using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QueeProject.Models.Entities;

public class Counter
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public int ServiceId { get; set; }

    public Service? Service { get; set; }

    public bool IsOpen { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime? UpdatedAt { get; set; }

    public string? AgentName { get; set; }

    public int? CurrentTicketId { get; set; }

    public Ticket? CurrentTicket { get; set; }
}
