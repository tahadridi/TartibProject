using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QueeProject.Data;
using QueeProject.Models.Entities;

namespace QueeProject.Controllers
{
    // Pas d'[Authorize] — accessible sans connexion
    public class DisplayController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DisplayController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Display/Queue
        public async Task<IActionResult> Queue()
        {
            // Counters actifs
            var counters = await _context.Counters
                .Include(c => c.Service)
                .Include(c => c.CurrentTicket)
                .Where(c => c.IsActive)
                .ToListAsync();

            // Tickets en attente aujourd'hui, groupés par service
            var waitingByService = await _context.Tickets
                .Include(t => t.Service)
                .Where(t => t.Status == TicketStatus.Waiting && t.CreatedAt.Date == DateTime.Today)
                .GroupBy(t => t.Service!.Name)
                .Select(g => new
                {
                    ServiceName = g.Key,
                    Count = g.Count(),
                    Next = g.OrderBy(t => t.CreatedAt).First().TicketNumber
                })
                .ToListAsync();

            ViewBag.Counters = counters;
            ViewBag.WaitingByService = waitingByService;
            ViewBag.LastUpdate = DateTime.Now.ToString("HH:mm:ss");

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> ApiAnnouncements()
        {
            var now = DateTime.UtcNow;
            var announcements = await _context.Announcements
                .Where(a => a.IsActive && (a.ExpiresAt == null || a.ExpiresAt > now))
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new {
                    id = a.Id,
                    title = a.Title,
                    body = a.Body,
                    type = a.Type == AnnouncementType.Info ? "info"
                          : a.Type == AnnouncementType.Warning ? "warning"
                          : "success"
                })
                .ToListAsync();

            return Json(announcements);
        }

        // API: GET /Display/ApiQueue — appelé par SignalR/AJAX
        [HttpGet]
        [HttpGet]
        public async Task<IActionResult> ApiQueue()
        {
            var now = DateTime.Now.TimeOfDay;

            var counters = await _context.Counters
                .Include(c => c.Service)
                .Include(c => c.CurrentTicket)
                .Where(c => c.IsActive)
                .Select(c => new {
                    id = c.Id,
                    name = c.Name,
                    isOpen = c.IsOpen,
                    serviceName = c.Service!.Name,
                    currentNum = (c.CurrentTicket != null &&
                 c.CurrentTicket.Status != TicketStatus.Completed &&
                 c.CurrentTicket.Status != TicketStatus.Absent &&
                 c.CurrentTicket.Status != TicketStatus.Cancelled)
    ? c.CurrentTicket.TicketNumber : "—",
                    currentStatus = (c.CurrentTicket != null &&
                 c.CurrentTicket.Status != TicketStatus.Completed &&
                 c.CurrentTicket.Status != TicketStatus.Absent &&
                 c.CurrentTicket.Status != TicketStatus.Cancelled)
    ? c.CurrentTicket.Status.ToString() : ""
                })
                .ToListAsync();

            var allWaiting = await _context.Tickets
                .Include(t => t.Service)
                .Where(t => t.Status == TicketStatus.Waiting
                         && t.CreatedAt.Date == DateTime.Today)
                .ToListAsync();

            var queue = allWaiting
                .Where(t => !t.IsReservation ||
                            (t.ScheduledTime.HasValue && t.ScheduledTime.Value <= now))
                .OrderBy(t => t.IsReservation && t.ScheduledTime.HasValue
                    ? t.ScheduledTime!.Value
                    : t.CreatedAt.TimeOfDay)
                .Select(t => new {
                    ticketNumber = t.TicketNumber,
                    serviceName = t.Service!.Name,
                    createdAt = t.CreatedAt,
                    isReservation = t.IsReservation,
                    scheduledTime = t.ScheduledTime.HasValue
                        ? t.ScheduledTime.Value.ToString(@"hh\:mm")
                        : (string?)null
                })
                .ToList();

            return Json(new
            {
                counters,
                queue,
                waiting = queue.Count,
                time = DateTime.Now.ToString("HH:mm:ss")
            });
        }
    }
}