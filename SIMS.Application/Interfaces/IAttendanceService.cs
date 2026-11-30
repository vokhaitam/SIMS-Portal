using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface IAttendanceService
{
    Task<IEnumerable<AttendanceDto>> GetAttendancesByCourseAndDateAsync(Guid courseId, DateTime date);
    Task<bool> SaveAttendanceAsync(Guid courseId, DateTime date, IEnumerable<AttendanceSaveItemDto> records);
    Task<IEnumerable<StudentAttendanceHistoryDto>> GetStudentAttendanceHistoryAsync(string userId);
}
