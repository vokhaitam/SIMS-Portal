using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface ISemesterService
{
    Task<IEnumerable<SemesterDto>> GetAllAsync();
    Task<SemesterDto?> GetByIdAsync(Guid id);
    Task CreateAsync(CreateSemesterDto dto);
    Task<bool> DeleteAsync(Guid id);
    Task<bool> SetActiveAsync(Guid id);
}
