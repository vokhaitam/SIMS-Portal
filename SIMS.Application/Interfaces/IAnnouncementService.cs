using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface IAnnouncementService
{
    Task<IEnumerable<AnnouncementDto>> GetAnnouncementsForRoleAsync(string? role);
    Task<IEnumerable<AnnouncementDto>> GetAllAnnouncementsAsync();
    Task<AnnouncementDto?> GetByIdAsync(Guid id);
    Task CreateAsync(CreateAnnouncementDto dto, string createdByUserId);
    Task<bool> DeleteAsync(Guid id);
    Task<bool> TogglePinAsync(Guid id);
}
