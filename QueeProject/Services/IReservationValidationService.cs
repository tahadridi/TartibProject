namespace QueeProject.Services
{
    public class ReservationValidationResult
    {
        public bool IsValid { get; set; }
        public string? ErrorMessage { get; set; }

        public static ReservationValidationResult Ok()
            => new() { IsValid = true };

        public static ReservationValidationResult Fail(string message)
            => new() { IsValid = false, ErrorMessage = message };
    }

    public interface IReservationValidationService
    {
        ReservationValidationResult ValidateTimeSlot(TimeSpan requestedTime);
        Task<ReservationValidationResult> ValidateSlotCapacityAsync(
            int serviceId, TimeSpan requestedTime);
    }
}