using SIMS.Application.DTOs;
using SIMS.Domain.Entities;

namespace SIMS.Application.Interfaces;

public interface IAdminPortalService
{
    Task<IEnumerable<DepartmentDto>> GetDepartmentsAsync();
    Task<DepartmentDto?> GetDepartmentByIdAsync(Guid id);
    Task<bool> CreateDepartmentAsync(CreateDepartmentDto dto);
    Task<bool> UpdateDepartmentAsync(UpdateDepartmentDto dto);
    Task<bool> DeleteDepartmentAsync(Guid id);

    Task<IEnumerable<FacultyDto>> GetFacultiesAsync();
    Task<FacultyDto?> GetFacultyByIdAsync(Guid id);
    Task<bool> CreateFacultyAsync(CreateFacultyDto dto);
    Task<bool> UpdateFacultyAsync(UpdateFacultyDto dto);
    Task<bool> DeleteFacultyAsync(Guid id);

    Task<DashboardStatsDto> GetDashboardStatsAsync();
    Task<AdminDashboardAnalyticsDto> GetDashboardAnalyticsAsync();
}
