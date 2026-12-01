using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class AuditService : IAuditService
{
    private readonly IUnitOfWork _unitOfWork;

    public AuditService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task LogActionAsync(string userId, string userName, string action, string entityName, string entityId, string details)
    {
        var auditLog = new AuditLog
        {
            UserId = userId ?? "system",
            UserName = userName ?? "System",
            Action = action ?? "Execute",
            EntityName = entityName ?? "System",
            EntityId = entityId ?? string.Empty,
            Details = details ?? string.Empty,
            Changes = details ?? string.Empty,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Repository<AuditLog>().AddAsync(auditLog);
        await _unitOfWork.CompleteAsync();
    }

    public async Task<IEnumerable<AuditLogDto>> GetLogsAsync(string? search = null, string? action = null)
    {
        var logs = await _unitOfWork.Repository<AuditLog>().GetAllAsync();

        var query = logs.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLowerInvariant();
            query = query.Where(l => l.UserName.ToLowerInvariant().Contains(s) ||
                                     l.Details.ToLowerInvariant().Contains(s) ||
                                     l.EntityName.ToLowerInvariant().Contains(s) ||
                                     l.Action.ToLowerInvariant().Contains(s));
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            query = query.Where(l => l.Action.Equals(action, StringComparison.OrdinalIgnoreCase));
        }

        return query
            .OrderByDescending(l => l.CreatedAt)
            .Select(l => new AuditLogDto
            {
                Id = l.Id,
                UserId = l.UserId,
                UserName = string.IsNullOrWhiteSpace(l.UserName) ? "System" : l.UserName,
                Action = l.Action,
                EntityName = l.EntityName,
                EntityId = l.EntityId,
                Details = string.IsNullOrWhiteSpace(l.Details) ? l.Changes : l.Details,
                Timestamp = l.CreatedAt
            });
    }
}
