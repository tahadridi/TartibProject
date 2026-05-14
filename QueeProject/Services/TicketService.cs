using Microsoft.EntityFrameworkCore;
using QRCoder;
using QueeProject.Models.Entities;
using QueeProject.Services;
using QueeProject.Data;

namespace QueeProject.Services
{
    public class TicketService : ITicketService
    {
        private readonly ApplicationDbContext _context;

        public TicketService(ApplicationDbContext context)
        {
            _context = context;
        }

        // ── Créer un nouveau ticket ──────────────────────────
        public async Task<Ticket> CreateTicketAsync(int serviceId, string? email = null)
        {
            // Check if current time is during lunch break (12:00 - 13:30)
            var currentTime = DateTime.Now.TimeOfDay;
            var lunchStart = new TimeSpan(12, 0, 0);
            var lunchEnd = new TimeSpan(13, 30, 0);

            if (currentTime >= lunchStart && currentTime < lunchEnd)
                throw new Exception("Le bureau est fermé pour la pause déjeuner (12:00 - 13:30)");

            var service = await _context.Services.FindAsync(serviceId)
                ?? throw new Exception("Service introuvable");

            // Compter les tickets du jour pour ce service
            var todayCount = await _context.Tickets
                .Where(t => t.ServiceId == serviceId
                         && t.CreatedAt.Date == DateTime.Today)
                .CountAsync();

            var ticketNumber = $"{service.Prefix}-{(todayCount + 1):D3}";

            // Position dans la file
            var position = await _context.Tickets
                .Where(t => t.ServiceId == serviceId
                         && t.Status == TicketStatus.Waiting
                         && t.CreatedAt.Date == DateTime.Today)
                .CountAsync() + 1;

            var ticket = new Ticket
            {
                TicketNumber = ticketNumber,
                UniqueToken = Guid.NewGuid().ToString("N"),
                ServiceId = serviceId,
                Position = position,
                Email = email,
                CreatedAt = DateTime.Now
            };

            // Générer le vrai QR Code
            ticket.QRCode = GenerateQRCode($"/Ticket/Status/{ticket.UniqueToken}");

            _context.Tickets.Add(ticket);
            await _context.SaveChangesAsync();

            return ticket;
        }

        // ── Générer QR Code en base64 ────────────────────────
        private string GenerateQRCode(string content)
        {
            using var qrGenerator = new QRCodeGenerator();
            var qrData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
            using var qrCode = new PngByteQRCode(qrData);
            var bytes = qrCode.GetGraphic(10);
            return $"data:image/png;base64,{Convert.ToBase64String(bytes)}";
        }

        // ── Récupérer ticket par token (QR Code) ─────────────
        public async Task<Ticket?> GetTicketByTokenAsync(string token)
        {
            return await _context.Tickets
                .Include(t => t.Service)
                .Include(t => t.Counter)
                .FirstOrDefaultAsync(t => t.UniqueToken == token);
        }

        // ── Récupérer ticket par ID ───────────────────────────
        public async Task<Ticket?> GetTicketByIdAsync(int id)
        {
            return await _context.Tickets
                .Include(t => t.Service)
                .Include(t => t.Counter)
                .FirstOrDefaultAsync(t => t.Id == id);
        }
        //Reservations
        public async Task<Ticket> CreateReservationAsync(
     int serviceId, string email, TimeSpan scheduledTime)
        {
            var service = await _context.Services.FindAsync(serviceId)
                ?? throw new Exception("Service introuvable");

            var todayCount = await _context.Tickets
                .Where(t => t.ServiceId == serviceId
                         && t.CreatedAt.Date == DateTime.Today)
                .CountAsync();

            var ticketNumber = $"{service.Prefix}-R{(todayCount + 1):D3}";

            var ticket = new Ticket
            {
                TicketNumber = ticketNumber,
                UniqueToken = Guid.NewGuid().ToString("N"),
                ServiceId = serviceId,
                Email = email,
                IsReservation = true,
                ScheduledTime = scheduledTime,
                Position = 0,
                // ✅ Not Waiting yet — pending until scheduled time
                Status = TicketStatus.Waiting,
                CreatedAt = DateTime.Now
            };

            ticket.QRCode = GenerateQRCode($"/Ticket/Status/{ticket.UniqueToken}");

            _context.Tickets.Add(ticket);
            await _context.SaveChangesAsync();

            return ticket;
        }
        // ── Liste des tickets en attente pour un service ──────
        public async Task<List<Ticket>> GetWaitingTicketsAsync(int serviceId)
        {
            var now = DateTime.Now.TimeOfDay;

            var allWaiting = await _context.Tickets
                .Where(t => t.ServiceId == serviceId
                         && t.Status == TicketStatus.Waiting
                         && t.CreatedAt.Date == DateTime.Today)
                .ToListAsync();

            return allWaiting
                .Where(t => !t.IsReservation ||
                            (t.ScheduledTime.HasValue && t.ScheduledTime.Value <= now))
                .OrderBy(t => t.IsReservation && t.ScheduledTime.HasValue
                    ? t.ScheduledTime!.Value
                    : t.CreatedAt.TimeOfDay)
                .ToList();
        }
        // ── Position dans la file ─────────────────────────────
        public async Task<int> GetPositionAsync(int ticketId)
        {
            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null || ticket.Status != TicketStatus.Waiting)
                return 0;

            // Reservations don't have a queue position
            if (ticket.IsReservation)
                return 0;

            var now = DateTime.Now.TimeOfDay;

            // Count only regular tickets + active reservations ahead in same service
            var allSameService = await _context.Tickets
                .Where(t => t.ServiceId == ticket.ServiceId
                         && t.Status == TicketStatus.Waiting
                         && t.CreatedAt.Date == DateTime.Today
                         && t.Id != ticketId)
                .ToListAsync();

            var countBefore = allSameService
                .Where(t =>
                    // regular ticket created before me
                    (!t.IsReservation && t.CreatedAt < ticket.CreatedAt)
                    ||
                    // reservation whose time has already arrived
                    (t.IsReservation && t.ScheduledTime.HasValue && t.ScheduledTime.Value <= now)
                )
                .Count();

            return countBefore ;
        }
        public async Task<Ticket?> RecallTicketAsync(int ticketId, int counterId)
        {
            var ticket = await _context.Tickets
                .Include(t => t.Service)
                .FirstOrDefaultAsync(t => t.Id == ticketId);

            if (ticket == null || ticket.Status != TicketStatus.Absent)
                return null;

            var counter = await _context.Counters.FindAsync(counterId);
            if (counter == null) return null;

            // Bring back to Called status
            ticket.Status = TicketStatus.Called;
            ticket.CalledAt = DateTime.Now;
            ticket.CounterId = counterId;

            counter.CurrentTicketId = ticket.Id;

            await _context.SaveChangesAsync();
            return ticket;
        }

        // ── Temps d'attente estimé en minutes ─────────────────
        public async Task<int> GetEstimatedWaitTimeAsync(int ticketId)
        {
            var ticket = await _context.Tickets
                .Include(t => t.Service)
                .FirstOrDefaultAsync(t => t.Id == ticketId);

            if (ticket == null) return 0;

            // For reservations not yet active — return minutes until scheduled time
            if (ticket.IsReservation && ticket.ScheduledTime.HasValue)
            {
                var now = DateTime.Now.TimeOfDay;
                if (ticket.ScheduledTime.Value > now)
                {
                    return (int)(ticket.ScheduledTime.Value - now).TotalMinutes;
                }
            }

            // For active tickets — calculate based on queue position
            var position = await GetPositionAsync(ticketId);
            if (position == 0) return 0;

            var activeCounters = await _context.Counters
                .CountAsync(c => c.ServiceId == ticket.ServiceId && c.IsOpen);

            if (activeCounters == 0) activeCounters = 1;

            var avgTime = ticket.Service?.AverageProcessingTime ?? 5;
            return (position * avgTime) / activeCounters;
        }

        // ── Annuler un ticket ─────────────────────────────────
        public async Task<bool> CancelTicketAsync(int ticketId)
        {
            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null || ticket.Status != TicketStatus.Waiting)
                return false;

            ticket.Status = TicketStatus.Cancelled;
            await _context.SaveChangesAsync();
            await UpdatePositionsAsync(ticket.ServiceId);
            return true;
        }

        // ── Appeler le prochain ticket ────────────────────────
        public async Task<Ticket?> CallNextTicketAsync(int counterId)
        {
            var counter = await _context.Counters
                .Include(c => c.Service)
                .FirstOrDefaultAsync(c => c.Id == counterId);

            if (counter == null) return null;

            // Complete current ticket if exists
            if (counter.CurrentTicketId.HasValue)
            {
                var current = await _context.Tickets
                    .FindAsync(counter.CurrentTicketId.Value);
                if (current != null && current.Status == TicketStatus.Called)
                {
                    current.Status = TicketStatus.Completed;
                    current.CompletedAt = DateTime.Now;
                }
            }

            // Fetch all waiting tickets for this service today
            var now = DateTime.Now.TimeOfDay;

            var allWaiting = await _context.Tickets
                .Where(t => t.ServiceId == counter.ServiceId
                         && t.Status == TicketStatus.Waiting
                         && t.CreatedAt.Date == DateTime.Today)
                .ToListAsync();

            // Filter in memory — reservations only if their time has arrived
            var next = allWaiting
                .Where(t => !t.IsReservation ||
                            (t.ScheduledTime.HasValue && t.ScheduledTime.Value <= now))
                .OrderBy(t => t.IsReservation && t.ScheduledTime.HasValue
                    ? t.ScheduledTime!.Value
                    : t.CreatedAt.TimeOfDay)
                .FirstOrDefault();

            if (next == null) return null;

            next.Status = TicketStatus.Called;
            next.CalledAt = DateTime.Now;
            next.CounterId = counterId;

            counter.CurrentTicketId = next.Id;

            await _context.SaveChangesAsync();
            await UpdatePositionsAsync(counter.ServiceId);

            return next;
        }

        // ── Terminer un ticket ────────────────────────────────
        public async Task<bool> CompleteTicketAsync(int ticketId)
        {
            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null) return false;

            ticket.Status = TicketStatus.Completed;
            ticket.CompletedAt = DateTime.Now;
            await _context.SaveChangesAsync();
            return true;
        }

        // ── Marquer absent ────────────────────────────────────
        public async Task<bool> MarkAsAbsentAsync(int ticketId)
        {
            var ticket = await _context.Tickets.FindAsync(ticketId);
            if (ticket == null) return false;

            ticket.Status = TicketStatus.Absent;
            await _context.SaveChangesAsync();
            await UpdatePositionsAsync(ticket.ServiceId);
            return true;
        }

        // ── Recalculer positions après changement ─────────────
        private async Task UpdatePositionsAsync(int serviceId)
        {
            var waiting = await _context.Tickets
                .Where(t => t.ServiceId == serviceId
                         && t.Status == TicketStatus.Waiting
                         && t.CreatedAt.Date == DateTime.Today
                         && !t.IsReservation)
                .OrderBy(t => t.CreatedAt)
                .ToListAsync();

            for (int i = 0; i < waiting.Count; i++)
                waiting[i].Position = i + 1;

            await _context.SaveChangesAsync();
        }
    }
}