using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using QueeProject.Data;
using QueeProject.Models.Entities;

namespace QueeProject.Services
{
    public class AuditService : IAuditService
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly UserManager<ApplicationUser> _userManager;

        public AuditService(
            ApplicationDbContext context,
            IHttpContextAccessor httpContextAccessor,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _userManager = userManager;
        }

        public async Task LogAsync(
    string action,
    string entity,
    string details,
    int? entityId = null,
    AuditSeverity severity = AuditSeverity.Info)
        {
            var httpContext = _httpContextAccessor.HttpContext;
            ApplicationUser? user = null;

            if (httpContext?.User?.Identity?.IsAuthenticated == true)
                user = await _userManager.GetUserAsync(httpContext.User);

            var ip = httpContext?.Connection?.RemoteIpAddress?.ToString() ?? "Unknown";

            var log = new AuditLog
            {
                UserId = user?.Id,
                UserName = user?.FullName ?? user?.UserName ?? "Système",
                UserRole = user?.Role.ToString(),
                Action = action,
                Entity = entity,
                EntityId = entityId,
                Details = details,
                IpAddress = ip,
                Severity = severity,
                CreatedAt = DateTime.UtcNow
            };

            _context.AuditLogs.Add(log);
            await _context.SaveChangesAsync();

            // Debug — remove in production
            Console.WriteLine($"[AUDIT] {log.CreatedAt:HH:mm:ss} | {log.Action} | {log.UserName} | {log.Details}");
        }
    }
}