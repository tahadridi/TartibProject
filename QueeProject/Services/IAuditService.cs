using QueeProject.Models.Entities;

namespace QueeProject.Services
{
    public interface IAuditService
    {
        Task LogAsync(
            string action,
            string entity,
            string details,
            int? entityId = null,
            AuditSeverity severity = AuditSeverity.Info);
    }
}