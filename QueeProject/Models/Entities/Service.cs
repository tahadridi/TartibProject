using System.ComponentModel.DataAnnotations;

namespace QueeProject.Models.Entities
{
    public class Service
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        [MaxLength(5)]
        public string Prefix { get; set; } = string.Empty;

        public int AverageProcessingTime { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }

        // Relations
        public ICollection<Counter> Counters { get; set; } = new List<Counter>();
        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
    }
}