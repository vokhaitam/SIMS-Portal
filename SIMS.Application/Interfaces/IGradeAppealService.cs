using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface IGradeAppealService
{
    Task<IEnumerable<GradeAppealDto>> GetAllAppealsAsync();
    Task<IEnumerable<GradeAppealDto>> GetAppealsByStudentAsync(string userId);
    Task<IEnumerable<GradeAppealDto>> GetAppealsByFacultyAsync(string userId);
    Task<GradeAppealDto?> GetByIdAsync(Guid id);
    Task<bool> CreateAppealAsync(CreateGradeAppealDto dto, string userId);
    Task<bool> ResolveAppealAsync(ResolveGradeAppealDto dto);
    Task<IEnumerable<CourseDto>> GetEnrolledCoursesForStudentAsync(string userId);
}
