using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface ITimetableService
{
    Task<IEnumerable<TimetableItemDto>> GetTimetableForUserAsync(string userId, string role);
}
