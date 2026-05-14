using Microsoft.EntityFrameworkCore;
using QueeProject.Data;
using QueeProject.Models.Entities;

namespace QueeProject.Services
{
    public class ReservationValidationService : IReservationValidationService
    {
        private readonly ApplicationDbContext _context;

        // Horaires d'ouverture
        private static readonly TimeSpan OpenMorning = new(8, 0, 0);
        private static readonly TimeSpan CloseMorning = new(12, 0, 0);
        private static readonly TimeSpan OpenAfternoon = new(13, 30, 0);
        private static readonly TimeSpan CloseAfternoon = new(17, 0, 0);

        // Max réservations par créneau de 30 min
        private const int MaxPerSlot = 5;

        public ReservationValidationService(ApplicationDbContext context)
        {
            _context = context;
        }

        public ReservationValidationResult ValidateTimeSlot(TimeSpan requestedTime)
        {
            // Vérifier si dans les horaires d'ouverture
            bool isMorning = requestedTime >= OpenMorning && requestedTime < CloseMorning;
            bool isAfternoon = requestedTime >= OpenAfternoon && requestedTime < CloseAfternoon;

            if (!isMorning && !isAfternoon)
            {
                // Vérifier si c'est la pause
                bool isBreak = requestedTime >= CloseMorning && requestedTime < OpenAfternoon;
                if (isBreak)
                    return ReservationValidationResult.Fail(
                        "Le bureau est fermé entre 12h00 et 13h30 (pause déjeuner).");

                return ReservationValidationResult.Fail(
                    "Le bureau est ouvert uniquement de 08h00 à 12h00 et de 13h30 à 17h00.");
            }

            // Vérifier si c'est aujourd'hui et l'heure est déjà passée
            if (DateTime.Now.TimeOfDay > requestedTime &&
                requestedTime.Hours < DateTime.Now.Hour)
                return ReservationValidationResult.Fail(
                    "Ce créneau est déjà passé. Choisissez un créneau futur.");

            return ReservationValidationResult.Ok();
        }

        public async Task<ReservationValidationResult> ValidateSlotCapacityAsync(
            int serviceId, TimeSpan requestedTime)
        {
            // Créneau = tranche de 30 minutes
            var slotStart = new TimeSpan(requestedTime.Hours,
                requestedTime.Minutes < 30 ? 0 : 30, 0);
            var slotEnd = slotStart.Add(new TimeSpan(0, 30, 0));

            // Compter les réservations existantes sur ce créneau
            var count = await _context.Tickets
                .Where(t => t.ServiceId == serviceId
                         && t.CreatedAt.Date == DateTime.Today
                         && t.Status == TicketStatus.Waiting
                         && t.ScheduledTime.HasValue
                         && t.ScheduledTime.Value >= slotStart
                         && t.ScheduledTime.Value < slotEnd)
                .CountAsync();

            if (count >= MaxPerSlot)
                return ReservationValidationResult.Fail(
                    $"Ce créneau est complet ({MaxPerSlot} réservations maximum). " +
                    $"Veuillez choisir un autre créneau.");

            return ReservationValidationResult.Ok();
        }
    }
}