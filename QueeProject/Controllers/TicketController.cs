    using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QueeProject.Data;
using QueeProject.Models.Entities;
using QueeProject.Services;

namespace QueeProject.Controllers
{
    public class TicketController : Controller
    {
        private readonly ITicketService _ticketService;
        private readonly IQueueNotificationService _notificationService;
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;

        // ✅ Un seul constructeur avec tous les services
        public TicketController(
            ITicketService ticketService,
            IQueueNotificationService notificationService,
            ApplicationDbContext context,
            IEmailService emailService)
        {
            _ticketService = ticketService;
            _notificationService = notificationService;
            _context = context;
            _emailService = emailService;
        }

        // GET: /Ticket/New
        public async Task<IActionResult> New()
        {
            var services = await _context.Services
                .Where(s => s.IsActive)
                .ToListAsync();
            return View(services);
        }

        // POST: /Ticket/Create
        [HttpPost]
        public async Task<IActionResult> Create(int serviceId, string? email)
        {
            try
            {
                // Check if any counter for this service is open
                var hasOpenCounter = await _context.Counters
                    .AnyAsync(c => c.ServiceId == serviceId && c.IsOpen && c.IsActive);

                var ticket = await _ticketService.CreateTicketAsync(serviceId, email);
                var position = await _ticketService.GetPositionAsync(ticket.Id);
                var estimatedTime = await _ticketService.GetEstimatedWaitTimeAsync(ticket.Id);

                await _notificationService.NotifyQueueUpdated(serviceId);

                // If service is closed — create alert and notify admin
                if (!hasOpenCounter)
                {
                    var service = await _context.Services.FindAsync(serviceId);
                    var alert = new ServiceAlert
                    {
                        ServiceId = serviceId,
                        TicketId = ticket.Id,
                        Message = $"Ticket '{ticket.TicketNumber}' pris pour le service '{service?.Name}' alors qu'aucun guichet n'est ouvert.",
                        Type = AlertType.ClosedService,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.ServiceAlerts.Add(alert);
                    await _context.SaveChangesAsync();

                    await _notificationService.NotifyAdminAlert(alert.Message, serviceId);
                }

                if (!string.IsNullOrEmpty(email))
                {
                    try
                    {
                        await _emailService.SendTicketConfirmationAsync(
                            email, ticket.TicketNumber, position, estimatedTime, ticket.QRCode);
                    }
                    catch (Exception ex)
                    {
                        // don't block on email failure but notify admin
                        await _notificationService.NotifyAdminAlert($"Échec envoi email confirmation à {email}: {ex.Message}", serviceId);
                    }
                }

                return RedirectToAction("Confirmation", new { token = ticket.UniqueToken });
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction("New");
            }
        }

        // GET: /Ticket/Confirmation/{token}
        public async Task<IActionResult> Confirmation(string token)
        {
            var ticket = await _ticketService.GetTicketByTokenAsync(token);
            if (ticket == null) return NotFound();

            ViewBag.Position = await _ticketService.GetPositionAsync(ticket.Id);
            ViewBag.EstimatedTime = await _ticketService.GetEstimatedWaitTimeAsync(ticket.Id);
            return View(ticket);
        }

        // GET: /Ticket/Status/{token}
        public async Task<IActionResult> Status(string token)
        {
            var ticket = await _ticketService.GetTicketByTokenAsync(token);
            if (ticket == null) return NotFound();

            ViewBag.Position = await _ticketService.GetPositionAsync(ticket.Id);
            ViewBag.EstimatedTime = await _ticketService.GetEstimatedWaitTimeAsync(ticket.Id);
            return View(ticket);
        }

        // POST: /Ticket/Cancel
        [HttpPost]
        public async Task<IActionResult> Cancel(int id, string token)
        {
            var ticket = await _ticketService.GetTicketByIdAsync(id);
            if (ticket == null) return NotFound();

            await _ticketService.CancelTicketAsync(id);
            await _notificationService.NotifyQueueUpdated(ticket.ServiceId);

            return RedirectToAction("Status", new { token });
        }

        // GET: /Ticket/ApiStatus/{token}
        [HttpGet]
        public async Task<IActionResult> ApiStatus(string token)
        {
            var ticket = await _ticketService.GetTicketByTokenAsync(token);
            if (ticket == null) return NotFound();

            return Json(new
            {
                ticketNumber = ticket.TicketNumber,
                status = ticket.Status.ToString(),
                statusCode = (int)ticket.Status,
                position = await _ticketService.GetPositionAsync(ticket.Id),
                estimatedTime = await _ticketService.GetEstimatedWaitTimeAsync(ticket.Id),
                counterName = ticket.Counter?.Name,
                calledAt = ticket.CalledAt
            });
        }
    }
}