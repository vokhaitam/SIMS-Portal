using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface IAuditService
{
    Task LogActionAsync(string userId, string userName, string action, string entityName, string entityId, string details);
    Task<IEnumerable<AuditLogDto>> GetLogsAsync(string? search = null, string? action = null);
}
