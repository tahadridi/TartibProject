using System.ComponentModel.DataAnnotations;

namespace QueeProject.Models.Entities
{
    public class AuditLog
    {
        public int Id { get; set; }

        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public string? UserRole { get; set; }

        [Required]
        public string Action { get; set; } = string.Empty;

        [Required]
        public string Entity { get; set; } = string.Empty;

        public int? EntityId { get; set; }

        [Required]
        public string Details { get; set; } = string.Empty;

        public string? IpAddress { get; set; }

        public AuditSeverity Severity { get; set; } = AuditSeverity.Info;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public enum AuditSeverity
    {
        Info = 0,
        Warning = 1,
        Critical = 2
    }
}