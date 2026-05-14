using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QueeProject.Data;
using QueeProject.Models.Entities;
using QueeProject.Services;

namespace QueeProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ITicketService _ticketService;
        private readonly IQueueNotificationService _notificationService;
        private readonly IAuditService _auditService;
        private readonly UserManager<ApplicationUser> _userManager;
        public AdminController(
            ApplicationDbContext context,
            ITicketService ticketService,
            IQueueNotificationService notificationService,
            IAuditService auditService,
    UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _ticketService = ticketService;
            _notificationService = notificationService;
            _auditService = auditService;
            _userManager = userManager;
        }

        public IActionResult Index() => RedirectToAction("Dashboard");

        public IActionResult Dashboard()
        {
            var today = DateTime.Today;
            var todayTickets = _context.Tickets.Where(t => t.CreatedAt.Date == today).ToList();

            ViewBag.TotalToday = todayTickets.Count;
            ViewBag.WaitingNow = todayTickets.Count(t => t.Status == TicketStatus.Waiting);
            ViewBag.CompletedToday = todayTickets.Count(t => t.Status == TicketStatus.Completed);

            var completedTickets = todayTickets.Where(t =>
                t.Status == TicketStatus.Completed &&
                t.CalledAt.HasValue &&
                t.CompletedAt.HasValue).ToList();

            var avgWaitTime = completedTickets.Any()
                ? completedTickets.Average(t => (t.CompletedAt!.Value - t.CalledAt!.Value).TotalMinutes)
                : 0;
            ViewBag.AvgWaitTime = Math.Round(avgWaitTime, 1);

            ViewBag.Counters = _context.Counters.Include(c => c.Service).ToList();
            ViewBag.RecentTickets = _context.Tickets
                .Include(t => t.Service)
                .Include(t => t.Counter)
                .OrderByDescending(t => t.CreatedAt)
                .Take(10).ToList();

            var hourlyData = new List<dynamic>();
            for (int hour = 0; hour < 24; hour++)
            {
                var startTime = today.AddHours(hour);
                var endTime = startTime.AddHours(1);
                var count = _context.Tickets.Count(t => t.CreatedAt >= startTime && t.CreatedAt < endTime);
                hourlyData.Add(new { Hour = hour, Count = count });
            }
            ViewBag.HourlyData = hourlyData;

            return View();
        }

        public IActionResult Services()
        {
            var services = _context.Services.ToList();
            return View(services);
        }

        public async Task<IActionResult> Counters(int? counterId = null)
        {
            var allCounters = await _context.Counters
                .Include(c => c.Service)
                .Include(c => c.CurrentTicket)
                .ToListAsync();

            var resolvedId = counterId ?? allCounters.FirstOrDefault()?.Id;

            Counter? selectedCounter = null;
            List<Ticket> waitingTickets = new();

            if (resolvedId != null)
            {
                selectedCounter = allCounters.FirstOrDefault(c => c.Id == resolvedId);
                if (selectedCounter != null)
                    waitingTickets = await _context.Tickets
                        .Where(t => t.ServiceId == selectedCounter.ServiceId
                                 && t.Status == TicketStatus.Waiting)
                        .OrderBy(t => t.Position)
                        .ToListAsync();
            }

            ViewBag.Services = await _context.Services.Where(s => s.IsActive).ToListAsync();
            ViewBag.AllCounters = allCounters;
            ViewBag.SelectedCounter = selectedCounter;
            ViewBag.WaitingTickets = waitingTickets;
            ViewBag.WaitingCount = waitingTickets.Count;

            return View(allCounters);
        }

        public IActionResult Settings()
        {
            var settings = _context.SystemSettings.FirstOrDefault();
            return View(settings);
        }

        public async Task<IActionResult> Logs(
    [FromQuery(Name = "action")] string? actionFilter = null,
    string? role = null,
    int page = 1)
        {
            int pageSize = 50;
            var query = _context.AuditLogs.AsQueryable();

            if (!string.IsNullOrEmpty(actionFilter))
                query = query.Where(l => l.Action == actionFilter);

            if (!string.IsNullOrEmpty(role))
                query = query.Where(l => l.UserRole == role);

            var total = await query.CountAsync();
            var logs = await query
                .OrderByDescending(l => l.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Total = total;
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalPages = (int)Math.Ceiling((double)total / pageSize);
            ViewBag.Action = actionFilter; 
            ViewBag.Role = role;
            ViewBag.Actions = await _context.AuditLogs
                .Select(l => l.Action)
                .Distinct()
                .ToListAsync();

            return View(logs);
        }

        public async Task<IActionResult> Users()
        {
            var agents = await _context.Users
                .Where(u => u.Role == UserRole.Agent)
                .Include(u => u.Counter)
                    .ThenInclude(c => c!.Service)
                .ToListAsync();

            ViewBag.Counters = await _context.Counters
                .Include(c => c.Service)
                .ToListAsync();

            return View(agents);
        }

        public async Task<IActionResult> Analytics()
        {
            var today = DateTime.Today;
            var thirtyDaysAgo = today.AddDays(-30);

            var allTickets = await _context.Tickets
                .Include(t => t.Service)
                .Include(t => t.Counter)
                .Where(t => t.CreatedAt >= thirtyDaysAgo)
                .ToListAsync();

            var ticketsPerDay = Enumerable.Range(0, 30)
                .Select(i => today.AddDays(-29 + i))
                .Select(date => new {
                    Date = date.ToString("dd/MM"),
                    Total = allTickets.Count(t => t.CreatedAt.Date == date),
                    Completed = allTickets.Count(t => t.CreatedAt.Date == date && t.Status == TicketStatus.Completed),
                    Cancelled = allTickets.Count(t => t.CreatedAt.Date == date && t.Status == TicketStatus.Cancelled),
                    Absent = allTickets.Count(t => t.CreatedAt.Date == date && t.Status == TicketStatus.Absent)
                }).ToList();

            var byStatus = new
            {
                Waiting = allTickets.Count(t => t.Status == TicketStatus.Waiting),
                Called = allTickets.Count(t => t.Status == TicketStatus.Called),
                Completed = allTickets.Count(t => t.Status == TicketStatus.Completed),
                Cancelled = allTickets.Count(t => t.Status == TicketStatus.Cancelled),
                Absent = allTickets.Count(t => t.Status == TicketStatus.Absent)
            };

            var byService = allTickets
                .GroupBy(t => t.Service?.Name ?? "Inconnu")
                .Select(g => new { Service = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ToList();

            var avgWaitPerDay = Enumerable.Range(0, 30)
                .Select(i => today.AddDays(-29 + i))
                .Select(date => {
                    var dayTickets = allTickets.Where(t =>
                        t.CreatedAt.Date == date && t.CalledAt.HasValue).ToList();
                    var avg = dayTickets.Any()
                        ? dayTickets.Average(t => (t.CalledAt!.Value - t.CreatedAt).TotalMinutes)
                        : 0;
                    return new { Date = date.ToString("dd/MM"), AvgWait = Math.Round(avg, 1) };
                }).ToList();

            var byCounter = allTickets
                .Where(t => t.Counter != null)
                .GroupBy(t => t.Counter!.Name)
                .Select(g => new {
                    Counter = g.Key,
                    Total = g.Count(),
                    Completed = g.Count(t => t.Status == TicketStatus.Completed),
                    AvgDuration = g.Where(t => t.CalledAt.HasValue && t.CompletedAt.HasValue).Any()
                        ? Math.Round(g.Where(t => t.CalledAt.HasValue && t.CompletedAt.HasValue)
                            .Average(t => (t.CompletedAt!.Value - t.CalledAt!.Value).TotalMinutes), 1)
                        : 0
                })
                .OrderByDescending(x => x.Total)
                .ToList();

            var byHour = Enumerable.Range(0, 24)
                .Select(h => new {
                    Hour = $"{h:00}h",
                    Count = allTickets.Count(t => t.CreatedAt.Hour == h)
                }).ToList();

            ViewBag.TotalTickets = allTickets.Count;
            ViewBag.CompletedRate = allTickets.Any()
                ? Math.Round((double)allTickets.Count(t => t.Status == TicketStatus.Completed) / allTickets.Count * 100, 1) : 0;
            ViewBag.AbsentRate = allTickets.Any()
                ? Math.Round((double)allTickets.Count(t => t.Status == TicketStatus.Absent) / allTickets.Count * 100, 1) : 0;
            ViewBag.AvgWaitTime = allTickets.Where(t => t.CalledAt.HasValue).Any()
                ? Math.Round(allTickets.Where(t => t.CalledAt.HasValue)
                    .Average(t => (t.CalledAt!.Value - t.CreatedAt).TotalMinutes), 1) : 0;
            ViewBag.AvgDuration = allTickets.Where(t => t.CalledAt.HasValue && t.CompletedAt.HasValue).Any()
                ? Math.Round(allTickets.Where(t => t.CalledAt.HasValue && t.CompletedAt.HasValue)
                    .Average(t => (t.CompletedAt!.Value - t.CalledAt!.Value).TotalMinutes), 1) : 0;
            ViewBag.BusiestHour = byHour.OrderByDescending(h => h.Count).First().Hour;
            ViewBag.TicketsPerDay = ticketsPerDay;
            ViewBag.ByStatus = byStatus;
            ViewBag.ByService = byService;
            ViewBag.AvgWaitPerDay = avgWaitPerDay;
            ViewBag.ByCounter = byCounter;
            ViewBag.ByHour = byHour;

            return View();
        }

        public async Task<IActionResult> Tickets(
            string? status = null,
            string? search = null,
            int? serviceId = null)
        {
            var query = _context.Tickets
                .Include(t => t.Service)
                .Include(t => t.Counter)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status) && Enum.TryParse<TicketStatus>(status, out var s))
                query = query.Where(t => t.Status == s);

            if (serviceId.HasValue)
                query = query.Where(t => t.ServiceId == serviceId);

            if (!string.IsNullOrEmpty(search))
                query = query.Where(t => t.TicketNumber.Contains(search) ||
                                         (t.Email != null && t.Email.Contains(search)));

            var tickets = await query.OrderByDescending(t => t.CreatedAt).ToListAsync();

            ViewBag.TotalCount = tickets.Count;
            ViewBag.WaitingCount = tickets.Count(t => t.Status == TicketStatus.Waiting);
            ViewBag.CalledCount = tickets.Count(t => t.Status == TicketStatus.Called);
            ViewBag.CompletedCount = tickets.Count(t => t.Status == TicketStatus.Completed);
            ViewBag.AbsentCount = tickets.Count(t => t.Status == TicketStatus.Absent);
            ViewBag.CancelledCount = tickets.Count(t => t.Status == TicketStatus.Cancelled);

            var completed = tickets.Where(t =>
                t.Status == TicketStatus.Completed &&
                t.CalledAt.HasValue && t.CompletedAt.HasValue).ToList();

            ViewBag.AvgDuration = completed.Any()
                ? Math.Round(completed.Average(t =>
                    (t.CompletedAt!.Value - t.CalledAt!.Value).TotalMinutes), 1) : 0;

            ViewBag.Services = await _context.Services.ToListAsync();
            ViewBag.Status = status;
            ViewBag.Search = search;
            ViewBag.ServiceId = serviceId;

            return View(tickets);
        }

       

        // ─── POST Actions ─────────────────────────────────────────────────

        [HttpPost]
        public async Task<IActionResult> AssignCounter(string userId, int? counterId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user != null)
            {
                // remember previous assignment to clear agent name on that counter
                var previousCounterId = user.CounterId;

                var counter = counterId.HasValue && counterId > 0
                    ? await _context.Counters.FindAsync(counterId) : null;

                user.CounterId = counterId == 0 ? null : counterId;

                // persist user change first
                await _context.SaveChangesAsync();

                // Clear AgentName on previous counter if changed
                if (previousCounterId.HasValue && previousCounterId != user.CounterId)
                {
                    var prev = await _context.Counters.FindAsync(previousCounterId.Value);
                    if (prev != null)
                    {
                        prev.AgentName = null;
                    }
                }

                // Set AgentName on new counter
                if (counter != null)
                {
                    counter.AgentName = user.FullName;
                }

                await _context.SaveChangesAsync();

                // Update security stamp so any existing sessions for that user are invalidated
                try
                {
                    await _userManager.UpdateSecurityStampAsync(user);
                }
                catch { /* non-fatal */ }

                // Notify the user (if connected) to reload so they pick up the new counter assignment
                try
                {
                    await _notificationService.NotifyUserReload(user.Id);
                }
                catch { }

                var detail = counter != null
                    ? $"Agent '{user.FullName}' assigné au guichet '{counter.Name}'"
                    : $"Agent '{user.FullName}' désassigné de son guichet";

                await _auditService.LogAsync("Affecter un guichet", "User", detail);
            }
            return RedirectToAction("Users");
        }

        [HttpPost]
        public async Task<IActionResult> CreateService(string name, string? description)
        {
            if (!string.IsNullOrEmpty(name))
            {
                var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var autoPrefix = string.Join("", words.Select(w => w[0].ToString().ToUpper()));
                autoPrefix = autoPrefix.Substring(0, Math.Min(3, autoPrefix.Length));

                var service = new Service
                {
                    Name = name,
                    Description = description,
                    Prefix = autoPrefix,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Services.Add(service);
                await _context.SaveChangesAsync();

                await _auditService.LogAsync("Création d’un service", "Service",
                    $"Service '{name}' (préfixe: {autoPrefix}) créé", service.Id);
            }
            return RedirectToAction("Services");
        }
        public async Task<IActionResult> Alerts()
        {
            var alerts = await _context.ServiceAlerts
                .Include(a => a.Service)
                .Include(a => a.Ticket)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            // Stats per service
            var byService = alerts
                .GroupBy(a => a.Service?.Name ?? "Inconnu")
                .Select(g => new {
                    Service = g.Key,
                    Total = g.Count(),
                    Unread = g.Count(a => !a.IsRead),
                    Closed = g.Count(a => a.Type == AlertType.ClosedService)
                })
                .OrderByDescending(x => x.Total)
                .ToList();

            ViewBag.ByService = byService;
            ViewBag.TotalUnread = alerts.Count(a => !a.IsRead);
            ViewBag.Total = alerts.Count;

            return View(alerts);
        }

        [HttpPost]
        public async Task<IActionResult> ApproveClose(int alertId, bool approve)
        {
            var alert = await _context.ServiceAlerts.FindAsync(alertId);
            if (alert == null) return RedirectToAction("Alerts");

            alert.IsProcessed = true;
            alert.IsApproved = approve;
            await _context.SaveChangesAsync();

            if (approve && alert.CounterId.HasValue)
            {
                var counter = await _context.Counters.FindAsync(alert.CounterId.Value);
                if (counter != null)
                {
                    counter.IsOpen = false;
                    await _context.SaveChangesAsync();
                    await _notificationService.NotifyQueueUpdated(counter.ServiceId);
                    await _auditService.LogAsync("ForceCloseApproved", "Counter", $"Fermeture forcée du guichet '{counter.Name}' (id:{counter.Id})", counter.Id);
                }
            }
            else
            {
                await _auditService.LogAsync("ForceCloseRejected", "ServiceAlert", $"Demande fermeture id:{alert.Id} rejetée", alert.Id);
            }

            return RedirectToAction("Alerts");
        }

        [HttpPost]
        public async Task<IActionResult> MarkAlertRead(int id)
        {
            var alert = await _context.ServiceAlerts.FindAsync(id);
            if (alert != null)
            {
                alert.IsRead = true;
                await _context.SaveChangesAsync();
                // If this is a reclamation, mark it processed as well so admin won't see approve/reject
                if (alert.Type == AlertType.Reclamation)
                {
                    alert.IsProcessed = true;
                    await _context.SaveChangesAsync();
                }
            }
            return RedirectToAction("Alerts");
        }

        [HttpPost]
        public async Task<IActionResult> MarkAllAlertsRead()
        {
            var unread = await _context.ServiceAlerts
                .Where(a => !a.IsRead).ToListAsync();
            unread.ForEach(a => a.IsRead = true);
            await _context.SaveChangesAsync();
            return RedirectToAction("Alerts");
        }

        // API for unread count (used by sidebar badge)
        [HttpGet]
        public async Task<IActionResult> ApiAlertCount()
        {
            var count = await _context.ServiceAlerts
                .CountAsync(a => !a.IsRead);
            return Json(new { count });
        }
        [HttpPost]
        public async Task<IActionResult> DeleteService(int id)
        {
            var service = await _context.Services.FindAsync(id);
            if (service != null)
            {
                await _auditService.LogAsync("Suppression d'un Service", "Service",
                    $"Service '{service.Name}' supprimé", id, AuditSeverity.Warning);
                _context.Services.Remove(service);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Services");
        }

        [HttpPost]
        public async Task<IActionResult> CreateCounter(string name, int serviceId)
        {
            if (!string.IsNullOrEmpty(name) && serviceId > 0)
            {
                var counter = new Counter
                {
                    Name = name,
                    ServiceId = serviceId,
                    IsActive = true,
                    IsOpen = false,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Counters.Add(counter);
                await _context.SaveChangesAsync();

                await _auditService.LogAsync("Creation d'un guichet", "Counter",
                    $"Guichet '{name}' créé", counter.Id);
            }
            return RedirectToAction("Counters");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteCounter(int id)
        {
            var counter = await _context.Counters.FindAsync(id);
            if (counter != null)
            {
                await _auditService.LogAsync("Suppression d'un guichet", "Counter",
                    $"Guichet '{counter.Name}' supprimé", id, AuditSeverity.Warning);
                _context.Counters.Remove(counter);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Counters");
        }

        [HttpPost]
        public async Task<IActionResult> AdminCallNext(int counterId)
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
            }
            return RedirectToAction("Counters", new { counterId });
        }

        // POST: /Admin/ClearOldWaitingTickets
        // Cancels waiting tickets created before today and resets counters referencing them
        [HttpPost]
        public async Task<IActionResult> ClearOldWaitingTickets()
        {
            var oldWaiting = await _context.Tickets
                .Where(t => t.Status == TicketStatus.Waiting && t.CreatedAt.Date < DateTime.Today)
                .ToListAsync();

            foreach (var t in oldWaiting)
                t.Status = TicketStatus.Cancelled;

            var oldIds = oldWaiting.Select(t => t.Id).ToList();
            var counters = await _context.Counters
                .Where(c => c.CurrentTicketId != null && oldIds.Contains(c.CurrentTicketId.Value))
                .ToListAsync();

            foreach (var c in counters)
            {
                c.CurrentTicketId = null;
                c.IsOpen = false;
            }

            await _context.SaveChangesAsync();

            await _auditService.LogAsync("ClearOldWaitingTickets", "Ticket",
                $"Annulé {oldWaiting.Count} anciens tickets et réinitialisé {counters.Count} guichets");

            TempData["Success"] = $"{oldWaiting.Count} anciens tickets annulés.";
            return RedirectToAction("Counters");
        }

        [HttpPost]
        public async Task<IActionResult> AdminComplete(int ticketId, int counterId)
        {
            var ticket = await _ticketService.GetTicketByIdAsync(ticketId);
            if (ticket != null)
            {
                await _ticketService.CompleteTicketAsync(ticketId);
                await _notificationService.NotifyQueueUpdated(ticket.ServiceId);
                await _notificationService.NotifyTicketCompleted(ticket.UniqueToken); 
                await _auditService.LogAsync("Terminer le ticket", "Ticket",
                    $"Ticket '{ticket.TicketNumber}' marqué terminé", ticketId);
            }
            return RedirectToAction("Counters", new { counterId });
        }
        public async Task<IActionResult> Announcements()
        {
            var announcements = await _context.Announcements
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();
            return View(announcements);
        }

        [HttpPost]
        public async Task<IActionResult> CreateAnnouncement(
            string title, string body, AnnouncementType type, string? expiresAt)
        {
            if (!string.IsNullOrEmpty(title) && !string.IsNullOrEmpty(body))
            {
                _context.Announcements.Add(new Announcement
                {
                    Title = title,
                    Body = body,
                    Type = type,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    ExpiresAt = string.IsNullOrEmpty(expiresAt)
                        ? null
                        : DateTime.Parse(expiresAt).ToUniversalTime()
                });
                await _context.SaveChangesAsync();
                await _auditService.LogAsync("CreateAnnouncement", "Announcement",
                    $"Annonce '{title}' créée");
                // notify display screens
                await _notificationService.NotifyAnnouncementsUpdated();
            }
            return RedirectToAction("Announcements");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAnnouncement(int id)
        {
            var ann = await _context.Announcements.FindAsync(id);
            if (ann != null)
            {
                await _auditService.LogAsync("DeleteAnnouncement", "Announcement",
                    $"Annonce '{ann.Title}' supprimée", id, AuditSeverity.Warning);
                _context.Announcements.Remove(ann);
                await _context.SaveChangesAsync();
                await _notificationService.NotifyAnnouncementsUpdated();
            }
            return RedirectToAction("Announcements");
        }
        [HttpPost]
        public async Task<IActionResult> CreateAgent(
    string fullName, string email, string password)
        {
            if (!string.IsNullOrEmpty(fullName) &&
                !string.IsNullOrEmpty(email) &&
                !string.IsNullOrEmpty(password))
            {
                var existing = await _userManager.FindByEmailAsync(email);
                if (existing != null)
                {
                    TempData["Error"] = "Un agent avec cet email existe déjà.";
                    return RedirectToAction("Users");
                }

                var agent = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    EmailConfirmed = true,
                    Role = UserRole.Agent
                };

                var result = await _userManager.CreateAsync(agent, password);
                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(agent, "Agent");
                    await _auditService.LogAsync("CreateAgent", "User",
                        $"Agent '{fullName}' ({email}) créé");
                    TempData["Success"] = $"Agent '{fullName}' créé avec succès.";
                }
                else
                {
                    TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
                }
            }
            return RedirectToAction("Users");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteAgent(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user != null && user.Role == UserRole.Agent)
            {
                await _auditService.LogAsync("DeleteAgent", "User",
                    $"Agent '{user.FullName}' supprimé", severity: AuditSeverity.Warning);
                await _userManager.DeleteAsync(user);
                TempData["Success"] = $"Agent '{user.FullName}' supprimé.";
            }
            return RedirectToAction("Users");
        }

        [HttpPost]
        public async Task<IActionResult> ToggleAnnouncement(int id)
        {
            var ann = await _context.Announcements.FindAsync(id);
            if (ann != null)
            {
                ann.IsActive = !ann.IsActive;
                await _context.SaveChangesAsync();
                await _auditService.LogAsync("ToggleAnnouncement", "Announcement",
                    $"Annonce '{ann.Title}' {(ann.IsActive ? "activée" : "désactivée")}", id);
                await _notificationService.NotifyAnnouncementsUpdated();
            }
            return RedirectToAction("Announcements");
        }
        [HttpPost]
        public async Task<IActionResult> AdminMarkAbsent(int ticketId, int counterId)
        {
            var ticket = await _ticketService.GetTicketByIdAsync(ticketId);
            if (ticket != null)
            {
                await _ticketService.MarkAsAbsentAsync(ticketId);
                await _notificationService.NotifyQueueUpdated(ticket.ServiceId);
                await _notificationService.NotifyTicketAbsent(ticket.UniqueToken); // ✅ added token
                await _auditService.LogAsync("Marquer comme absent", "Ticket",
                    $"Ticket '{ticket.TicketNumber}' marqué absent", ticketId, AuditSeverity.Warning);
            }
            return RedirectToAction("Counters", new { counterId });
        }

        [HttpPost]
        public async Task<IActionResult> AdminToggleCounter(int counterId)
        {
            var counter = await _context.Counters.FindAsync(counterId);
            if (counter != null)
            {
                counter.IsOpen = !counter.IsOpen;
                await _context.SaveChangesAsync();
                await _auditService.LogAsync("Ouvrir/Fermer", "Counter",
                    $"Guichet '{counter.Name}' {(counter.IsOpen ? "ouvert" : "fermé")}",
                    counterId, counter.IsOpen ? AuditSeverity.Info : AuditSeverity.Warning);
            }
            return RedirectToAction("Counters", new { counterId });
        }

        [HttpPost]
        public async Task<IActionResult> AdminCancelTicket(int id, int counterId)
        {
            var ticket = await _context.Tickets.FindAsync(id);
            if (ticket != null && ticket.Status == TicketStatus.Waiting)
            {
                ticket.Status = TicketStatus.Cancelled;
                await _context.SaveChangesAsync();
                await _notificationService.NotifyTicketCancelled(ticket.UniqueToken);
                await _auditService.LogAsync("Annuler le ticket (admin)", "Ticket",
                    $"Ticket '{ticket.TicketNumber}' annulé par l'admin", id, AuditSeverity.Warning);
            }
            return RedirectToAction("Counters", new { counterId });
        }

        [HttpPost]
        public async Task<IActionResult> CancelTicket(int id)
        {
            var ticket = await _context.Tickets.FindAsync(id);
            if (ticket != null && ticket.Status == TicketStatus.Waiting)
            {
                ticket.Status = TicketStatus.Cancelled;
                await _context.SaveChangesAsync();
                await _notificationService.NotifyTicketCancelled(ticket.UniqueToken); // ✅ added
                await _auditService.LogAsync("Annuler le ticket", "Ticket",
                    $"Ticket '{ticket.TicketNumber}' annulé par l'admin",
                    id, AuditSeverity.Warning);
            }
            return RedirectToAction("Tickets");
        }

        [HttpPost]
        public async Task<IActionResult> SaveSettings(
            int absenceDelayMinutes,
            int reservationTimeWindowHours,
            int maxReservationsPerDay)
        {
            var settings = _context.SystemSettings.FirstOrDefault();
            if (settings != null)
            {
                settings.AbsenceDelayMinutes = absenceDelayMinutes;
                settings.ReservationTimeWindowHours = reservationTimeWindowHours;
                settings.MaxReservationsPerDay = maxReservationsPerDay;
                settings.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                await _auditService.LogAsync("Mise à jour des paramètres", "SystemSettings",
                    "Paramètres système mis à jour", null, AuditSeverity.Warning);
            }
            return RedirectToAction("Settings");
        }
    }
}