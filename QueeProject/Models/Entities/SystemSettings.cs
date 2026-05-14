using System.ComponentModel.DataAnnotations;

namespace QueeProject.Models.Entities
{
    public class SystemSettings
    {
        [Key]
        public int Id { get; set; } = 1;
        
        public int AbsenceDelayMinutes { get; set; } = 15;
        
        public int ReservationTimeWindowHours { get; set; } = 24;
        
        public int MaxReservationsPerDay { get; set; } = 100;

        public DateTime CreatedAt { get; set; }
        
        public DateTime? UpdatedAt { get; set; }
    }
}