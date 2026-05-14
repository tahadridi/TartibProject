using System.ComponentModel.DataAnnotations;

namespace QueeProject.Models.Entities
{
    public class Announcement
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string Body { get; set; } = string.Empty;

        public AnnouncementType Type { get; set; } = AnnouncementType.Info;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ExpiresAt { get; set; }
    }

    public enum AnnouncementType
    {
        Info = 0,
        Success = 1,
        Warning = 2
    }
}