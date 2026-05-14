using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QueeProject.Data;
using QueeProject.Models.Entities;
using QueeProject.Services;

namespace QueeProject.Controllers
{
    [Authorize(Roles = "Agent,Admin")]
    public class AgentController : Controller
    {
        private readonly ITicketService _ticketService;
        private readonly IQueueNotificationService _notificationService;
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAuditService _auditService;

        public AgentController(
            ITicketService ticketService,
            IQueueNotificationService notificationService,
            ApplicationDbContext context,
            IEmailService emailService,
            UserManager<ApplicationUser> userManager,
            IAuditService auditService)
        {
            _ticketService = ticketService;
            _notificationService = notificationService;
            _context = context;
            _emailService = emailService;
            _userManager = userManager;
            _auditService = auditService;
        }

        // GET: /Agent/Dashboard
        public async Task<IActionResult> Dashboard(int? counterId = null)
        {
            var allCounters = await _context.Counters
                .Include(c => c.Service)
                .ToListAsync();

            ViewBag.AllCounters = allCounters;

            // Get the logged-in agent's assigned counter
            var user = await _userManager.GetUserAsync(User);

            // If this is a regular agent (based on identity role) and no counterId provided, redirect to their assigned counter
            if (User.IsInRole("Agent") && counterId == null)
            {
                if (user != null && user.CounterId.HasValue)
                    return RedirectToAction("Dashboard", new { counterId = user.CounterId.Value });
                // otherwise proceed with null (will show empty state)
            }

            // URL param takes priority, then agent's assigned counter
            var resolvedId = counterId ?? user?.CounterId;

            if (resolvedId == null)
            {
                ViewBag.WaitingTickets = new List<Ticket>();
                ViewBag.WaitingCount = 0;
                return View("Dashboard", null);
            }

            var counter = await _context.Counters
                .Include(c => c.Service)
                .Include(c => c.CurrentTicket)
                .FirstOrDefaultAsync(c => c.Id == resolvedId);

            if (counter == null)
            {
                ViewBag.WaitingTickets = new List<Ticket>();
                ViewBag.WaitingCount = 0;
                return View("Dashboard", null);
            }
            var lastAbsent = await _context.Tickets
       .Where(t => t.CounterId == counter.Id
                && t.Status == TicketStatus.Absent
                && t.CreatedAt.Date == DateTime.Today)
       .OrderByDescending(t => t.CalledAt)
       .FirstOrDefaultAsync();

            ViewBag.LastAbsentTicket = lastAbsent;


            var waitingTickets = await _ticketService.GetWaitingTicketsAsync(counter.ServiceId);
            ViewBag.WaitingTickets = waitingTickets;
            ViewBag.WaitingCount = waitingTickets.Count;

            // Decide whether to show the themed "force close" button:
            // Show only when counter is open, there are waiting tickets for the service,
            // and there is no other open & active counter for the same service.
            var otherOpen = await _context.Counters
                .AnyAsync(c => c.ServiceId == counter.ServiceId && c.Id != counter.Id && c.IsOpen && c.IsActive);
            // Show the force-close button ONLY when the user attempted to close (ToggleCounter) and was blocked.
            var showBtn = false;
            if (TempData.ContainsKey("ShowForceCloseForCounter") && TempData["ShowForceCloseForCounter"]?.ToString() == counter.Id.ToString())
            {
                showBtn = true;
            }
            ViewBag.ShowForceCloseButton = showBtn;

            // Agent's reclamations
            var agentId = user?.Id;
            if (!string.IsNullOrEmpty(agentId))
            {
            var reclamations = await _context.ServiceAlerts
                    .Where(a => a.Type == AlertType.Reclamation && a.IsProcessed && a.Message.Contains($"AgentId:{agentId}"))
                    .OrderByDescending(a => a.CreatedAt)
                    .Take(20)
                    .ToListAsync();
                ViewBag.AgentReclamations = reclamations;
            }

            return View("Dashboard", counter);
        }

        // POST: /Agent/CallNext
        [HttpPost]
        public async Task<IActionResult> CallNext(int counterId)
        {
            var ticket = await _ticketService.CallNextTicketAsync(counterId);
            if (ticket != null)
            {
                var counter = await _context.Counters.FindAsync(counterId);
                var counterName = counter?.Name ?? "Guichet";
                await _notificationService.NotifyTicketCalled(
                    ticket.Id, ticket.UniqueToken, ticket.TicketNumber, counterName);
                await _notificationService.NotifyQueueUpdated(ticket.ServiceId);

                await _auditService.LogAsync("Appeler le suivant", "Ticket",
                    $"Ticket '{ticket.TicketNumber}' appelé au {counterName}", ticket.Id);

                if (!string.IsNullOrEmpty(ticket.Email))
                {
                    try
                    {
                        await _emailService.SendTurnNotificationAsync(ticket.Email, ticket.TicketNumber, counterName);
                        await _auditService.LogAsync("EmailSent", "Ticket",
                            $"Notification envoyé à {ticket.Email} pour le ticket {ticket.TicketNumber}", ticket.Id);
                    }
                    catch (Exception ex)
                    {
                        await _auditService.LogAsync("EmailFailed", "Ticket",
                            $"Échec envoi notification à {ticket.Email} pour le ticket {ticket.TicketNumber}: {ex.Message}", ticket.Id, AuditSeverity.Warning);
                    }
                }
            }
            return RedirectToAction("Dashboard", new { counterId });
        }

        [HttpPost]
        public async Task<IActionResult> Complete(int ticketId, int counterId)
        {
            var ticket = await _ticketService.GetTicketByIdAsync(ticketId);
            if (ticket != null)
            {
                await _ticketService.CompleteTicketAsync(ticketId);
                await _notificationService.NotifyQueueUpdated(ticket.ServiceId);
                await _notificationService.NotifyTicketCompleted(ticket.UniqueToken);
                await _auditService.LogAsync("CompleteTicket", "Ticket",
                    $"Ticket '{ticket.TicketNumber}' terminé", ticketId);
            }
            return RedirectToAction("Dashboard", new { counterId });
        }

        [HttpPost]
        public async Task<IActionResult> RecallTicket(int ticketId, int counterId)
        {
            var ticket = await _ticketService.RecallTicketAsync(ticketId, counterId);
            if (ticket != null)
            {
                var counter = await _context.Counters.FindAsync(counterId);
                var counterName = counter?.Name ?? "Guichet";
                await _notificationService.NotifyTicketCalled(
                    ticket.Id, ticket.UniqueToken, ticket.TicketNumber, counterName);
                await _notificationService.NotifyQueueUpdated(ticket.ServiceId);

                await _auditService.LogAsync("RecallTicket", "Ticket",
                    $"Ticket '{ticket.TicketNumber}' rappelé au {counterName}", ticket.Id);

                if (!string.IsNullOrEmpty(ticket.Email))
                {
                    try
                    {
                        await _emailService.SendTurnNotificationAsync(ticket.Email, ticket.TicketNumber, counterName);
                        await _auditService.LogAsync("EmailSent", "Ticket",
                            $"Rappel - notification envoyé à {ticket.Email} pour le ticket {ticket.TicketNumber}", ticket.Id);
                    }
                    catch (Exception ex)
                    {
                        await _auditService.LogAsync("EmailFailed", "Ticket",
                            $"Rappel - échec envoi notification à {ticket.Email} pour le ticket {ticket.TicketNumber}: {ex.Message}", ticket.Id, AuditSeverity.Warning);
                    }
                }
            }
            return RedirectToAction("Dashboard", new { counterId });
        }

        [HttpPost]
        public async Task<IActionResult> MarkAbsent(int ticketId, int counterId)
        {
            var ticket = await _ticketService.GetTicketByIdAsync(ticketId);
            if (ticket != null)
            {
                await _ticketService.MarkAsAbsentAsync(ticketId);
                await _notificationService.NotifyQueueUpdated(ticket.ServiceId);
                await _notificationService.NotifyTicketAbsent(ticket.UniqueToken);

                // send absent email if present
                if (!string.IsNullOrEmpty(ticket.Email))
                {
                    try
                    {
                        await _emailService.SendAbsentNotificationAsync(ticket.Email, ticket.TicketNumber);
                        await _auditService.LogAsync("EmailAbsentSent", "Ticket",
                            $"Email d'absence envoyé à {ticket.Email}", ticketId);
                    }
                    catch (Exception ex)
                    {
                        await _auditService.LogAsync("EmailAbsentFailed", "Ticket",
                            $"Échec envoi email d'absence à {ticket.Email}: {ex.Message}", ticketId, AuditSeverity.Warning);
                    }
                }

                await _auditService.LogAsync("MarkAbsent", "Ticket",
                    $"Ticket '{ticket.TicketNumber}' absent", ticketId, AuditSeverity.Warning);
            }
            return RedirectToAction("Dashboard", new { counterId });
        }

        [HttpPost]
        public async Task<IActionResult> CancelTicket(int id)
        {
            var ticket = await _context.Tickets.FindAsync(id);
            if (ticket != null && ticket.Status == TicketStatus.Waiting)
            {
                ticket.Status = TicketStatus.Cancelled;
                await _context.SaveChangesAsync();
                await _notificationService.NotifyTicketCancelled(ticket.UniqueToken); // ← add
                await _auditService.LogAsync("CancelTicket", "Ticket",
                    $"Ticket '{ticket.TicketNumber}' annulé par l'admin",
                    id, AuditSeverity.Warning);
            }
            return RedirectToAction("Tickets");
        }

        [HttpPost]
        public async Task<IActionResult> ToggleCounter(int counterId)
        {
            var counter = await _context.Counters.FindAsync(counterId);
            if (counter == null)
                return RedirectToAction("Dashboard", new { counterId });

            // If attempting to close
            if (counter.IsOpen)
            {
                // Are there waiting tickets for this service?
                var waitingCount = await _context.Tickets
                    .CountAsync(t => t.ServiceId == counter.ServiceId && t.Status == TicketStatus.Waiting);

                if (waitingCount > 0)
                {
                    // Is there another open & active counter for same service?
                    var otherOpen = await _context.Counters
                        .AnyAsync(c => c.ServiceId == counter.ServiceId && c.Id != counter.Id && c.IsOpen && c.IsActive);

                    if (!otherOpen)
                    {
                        // Not allowed to close — instruct user to request force close instead
                        TempData["Error"] = "Impossible de fermer : il n'y a pas d'autre guichet ouvert pour ce service et des clients sont en attente. Utilisez 'Fermeture d'urgence' pour demander l'autorisation admin.";
                        // signal dashboard to show the force-close button for this counter
                        TempData["ShowForceCloseForCounter"] = counterId;
                        return RedirectToAction("Dashboard", new { counterId });
                    }
                }
            }

            // Toggle allowed
            counter.IsOpen = !counter.IsOpen;
            await _context.SaveChangesAsync();
            await _auditService.LogAsync("Ouvrir/Fermer le guichet", "Counter",
                $"Guichet '{counter.Name}' {(counter.IsOpen ? "ouvert" : "fermé")}", counterId, counter.IsOpen ? AuditSeverity.Info : AuditSeverity.Warning);

            return RedirectToAction("Dashboard", new { counterId });
        }

        // POST: /Agent/ForceClose
        // Create an alert to request admin approval to close a counter despite waiting customers
        [HttpPost]
        public async Task<IActionResult> ForceClose(int counterId, string? reason)
        {
            var counter = await _context.Counters.Include(c => c.Service).FirstOrDefaultAsync(c => c.Id == counterId);
            if (counter == null)
                return RedirectToAction("Dashboard");
            // Re-evaluate guard: ensure force-close still applicable
            var waitingCount = await _context.Tickets.CountAsync(t => t.ServiceId == counter.ServiceId && t.Status == TicketStatus.Waiting);
            var otherOpen = await _context.Counters.AnyAsync(c => c.ServiceId == counter.ServiceId && c.Id != counter.Id && c.IsOpen && c.IsActive);
            if (!(counter.IsOpen && waitingCount > 0 && !otherOpen))
            {
                TempData["Error"] = "La fermeture d'urgence n'est pas applicable : conditions non remplies.";
                return RedirectToAction("Dashboard", new { counterId });
            }

            // create alert
            var msg = $"Demande de fermeture d'urgence du guichet '{counter.Name}' pour le service '{counter.Service?.Name}'";
            if (!string.IsNullOrWhiteSpace(reason))
                msg += "\nRaison: " + reason;

            var alert = new ServiceAlert
            {
                ServiceId = counter.ServiceId,
                CounterId = counter.Id,
                TicketId = null,
                Message = msg,
                Type = AlertType.ClosedService,
                CreatedAt = DateTime.UtcNow,
                IsRead = false,
                IsProcessed = false,
                IsApproved = null
            };
            _context.ServiceAlerts.Add(alert);
            await _context.SaveChangesAsync();

            // notify admins via SignalR
            await _notificationService.NotifyAdminAlert(alert.Message, counter.ServiceId);

            await _auditService.LogAsync("ForceCloseRequested", "Counter", $"Demande fermeture d'urgence guichet '{counter.Name}' (id:{counter.Id})", counter.Id);

            TempData["Info"] = "Demande envoyée aux administrateurs pour approbation.";
            return RedirectToAction("Dashboard", new { counterId = counterId });
        }

        // GET: /Agent/GetCounterStats?counterId=1
        [HttpGet]
        public async Task<IActionResult> GetCounterStats(int counterId)
        {
            var today = DateTime.Today;

            var processedToday = await _context.Tickets
                .CountAsync(t => t.CounterId == counterId && t.Status == TicketStatus.Completed && t.CompletedAt.HasValue && t.CompletedAt.Value.Date == today);

            var processed30Days = await _context.Tickets
                .CountAsync(t => t.CounterId == counterId && t.Status == TicketStatus.Completed && t.CompletedAt.HasValue && t.CompletedAt.Value >= today.AddDays(-30));

            var durationQuery = _context.Tickets
                .Where(t => t.CounterId == counterId && t.Status == TicketStatus.Completed && t.CalledAt.HasValue && t.CompletedAt.HasValue);

            double avgDuration = 0;
            if (await durationQuery.AnyAsync())
            {
                avgDuration = Math.Round(await durationQuery.AverageAsync(t => (t.CompletedAt!.Value - t.CalledAt!.Value).TotalMinutes), 1);
            }

            // hourly distribution for today based on CompletedAt
            var hourlyCompleted = await _context.Tickets
                .Where(t => t.CounterId == counterId && t.Status == TicketStatus.Completed && t.CompletedAt.HasValue && t.CompletedAt.Value.Date == today)
                .GroupBy(t => t.CompletedAt!.Value.Hour)
                .Select(g => new { Hour = g.Key, Count = g.Count() })
                .ToListAsync();

            var hours = Enumerable.Range(0, 24).Select(h => new {
                Hour = h,
                Count = hourlyCompleted.FirstOrDefault(x => x.Hour == h)?.Count ?? 0
            }).ToList();

            return Json(new {
                processedToday,
                processed30Days,
                avgDuration,
                hourly = hours
            });
        }

        // POST: /Agent/SendReclamation
        [HttpPost]
        public async Task<IActionResult> SendReclamation(int counterId, string subject, string message)
        {
            var counter = await _context.Counters.FindAsync(counterId);
            var user = await _userManager.GetUserAsync(User);

            var alert = new ServiceAlert
            {
                ServiceId = counter?.ServiceId ?? 0,
                CounterId = counterId,
                TicketId = null,
                // include agent id marker so we can filter reclamations per-agent without DB schema change
                Message = $"Réclamation: {subject}\n{message}\nAgent: {user?.FullName}\nAgentId:{user?.Id}",
                Type = AlertType.Reclamation,
                CreatedAt = DateTime.UtcNow,
                IsRead = false,
                IsProcessed = false,
                IsApproved = null
            };

            // Note: CreatedBy fields removed from model to avoid DB migration here.

            _context.ServiceAlerts.Add(alert);
            await _context.SaveChangesAsync();

            try { await _notificationService.NotifyAdminAlert(alert.Message, alert.ServiceId); } catch { }

            await _auditService.LogAsync("SendReclamation", "ServiceAlert",
                $"Réclamation envoyée depuis le guichet '{counter?.Name}'", counterId);

            TempData["Info"] = "Réclamation envoyée aux administrateurs.";
            return RedirectToAction("Dashboard", new { counterId });
        }
    }
}