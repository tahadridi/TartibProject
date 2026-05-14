using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QueeProject.Data;
using QueeProject.Services;
namespace QueeProject.Controllers
{
    public class ReservationController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ITicketService _ticketService;
        private readonly IEmailService _emailService;
        private readonly IReservationValidationService _validation;

        public ReservationController(
            ApplicationDbContext context,
            ITicketService ticketService,
            IEmailService emailService,
            IReservationValidationService validation)
        {
            _context = context;
            _ticketService = ticketService;
            _emailService = emailService;
            _validation = validation;
        }

        public async Task<IActionResult> New()
        {
            ViewBag.Services = await _context.Services
                .Where(s => s.IsActive).ToListAsync();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            int serviceId, string email, string scheduledTime)
        {
            // Validation email
            if (string.IsNullOrEmpty(email))
            {
                TempData["Error"] = "L'email est obligatoire pour une réservation.";
                return RedirectToAction("New");
            }

            // Parser le créneau
            if (!TimeSpan.TryParse(scheduledTime, out var timeSlot))
            {
                TempData["Error"] = "Créneau invalide.";
                return RedirectToAction("New");
            }

            // Valider les horaires
            var timeCheck = _validation.ValidateTimeSlot(timeSlot);
            if (!timeCheck.IsValid)
            {
                TempData["Error"] = timeCheck.ErrorMessage;
                return RedirectToAction("New");
            }

            // Valider la capacité du créneau
            var capacityCheck = await _validation
                .ValidateSlotCapacityAsync(serviceId, timeSlot);
            if (!capacityCheck.IsValid)
            {
                TempData["Error"] = capacityCheck.ErrorMessage;
                return RedirectToAction("New");
            }

            // Créer le ticket avec le créneau réservé
            var ticket = await _ticketService.CreateReservationAsync(serviceId, email, timeSlot);

            var position = await _ticketService.GetPositionAsync(ticket.Id);
            var estimatedTime = await _ticketService.GetEstimatedWaitTimeAsync(ticket.Id);

            try
            {
                await _emailService.SendTicketConfirmationAsync(
                    email, ticket.TicketNumber, position, estimatedTime, ticket.QRCode);
            }
            catch
            {
                // Ne pas bloquer la réservation si l'email échoue
            }

            return RedirectToAction("Confirmation",
                "Ticket", new { token = ticket.UniqueToken });
        }
    }
}