using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class AnnouncementService : IAnnouncementService
{
    private readonly IUnitOfWork _unitOfWork;

    public AnnouncementService(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

    public async Task<IEnumerable<AnnouncementDto>> GetAnnouncementsForRoleAsync(string? role)
    {
        var all = await _unitOfWork.Repository<Announcement>().GetAllAsync();
        var users = await _unitOfWork.Repository<AppUser>().GetAllAsync();

        return all
            .Where(a => a.TargetRole == null || a.TargetRole == role)
            .OrderByDescending(a => a.IsPinned)
            .ThenByDescending(a => a.CreatedAt)
            .Select(a => Map(a, users));
    }

    public async Task<IEnumerable<AnnouncementDto>> GetAllAnnouncementsAsync()
    {
        var all = await _unitOfWork.Repository<Announcement>().GetAllAsync();
        var users = await _unitOfWork.Repository<AppUser>().GetAllAsync();
        return all.OrderByDescending(a => a.IsPinned).ThenByDescending(a => a.CreatedAt).Select(a => Map(a, users));
    }

    public async Task<AnnouncementDto?> GetByIdAsync(Guid id)
    {
        var a = await _unitOfWork.Repository<Announcement>().GetByIdAsync(id);
        if (a == null) return null;
        var users = await _unitOfWork.Repository<AppUser>().GetAllAsync();
        return Map(a, users);
    }

    public async Task CreateAsync(CreateAnnouncementDto dto, string createdByUserId)
    {
        var announcement = new Announcement
        {
            Title = dto.Title.Trim(),
            Content = dto.Content.Trim(),
            TargetRole = string.IsNullOrWhiteSpace(dto.TargetRole) ? null : dto.TargetRole,
            IsPinned = dto.IsPinned,
            CreatedByUserId = createdByUserId,
            CreatedAt = DateTime.UtcNow
        };
        await _unitOfWork.Repository<Announcement>().AddAsync(announcement);
        await _unitOfWork.CompleteAsync();
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var a = await _unitOfWork.Repository<Announcement>().GetByIdAsync(id);
        if (a == null) return false;
        _unitOfWork.Repository<Announcement>().Remove(a);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<bool> TogglePinAsync(Guid id)
    {
        var a = await _unitOfWork.Repository<Announcement>().GetByIdAsync(id);
        if (a == null) return false;
        a.IsPinned = !a.IsPinned;
        _unitOfWork.Repository<Announcement>().Update(a);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    private static AnnouncementDto Map(Announcement a, IEnumerable<AppUser> users)
    {
        var user = users.FirstOrDefault(u => u.Id == a.CreatedByUserId);
        return new AnnouncementDto
        {
            Id = a.Id,
            Title = a.Title,
            Content = a.Content,
            TargetRole = a.TargetRole,
            IsPinned = a.IsPinned,
            CreatedByName = user != null ? $"{user.FirstName} {user.LastName}".Trim() : "Admin",
            CreatedAt = a.CreatedAt
        };
    }
}
