using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class AttendanceService : IAttendanceService
{
    private readonly IUnitOfWork _unitOfWork;

    public AttendanceService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<AttendanceDto>> GetAttendancesByCourseAndDateAsync(Guid courseId, DateTime date)
    {
        var targetDate = date.Date;
        var enrollments = await _unitOfWork.Repository<Enrollment>().FindAsync(e => e.CourseId == courseId);
        var existingAttendances = await _unitOfWork.Repository<Attendance>()
            .FindAsync(a => a.CourseId == courseId && a.Date.Date == targetDate);

        var attendanceDict = existingAttendances.ToDictionary(a => a.StudentId);
        var users = (await _unitOfWork.Repository<AppUser>().GetAllAsync()).ToList();
        var students = (await _unitOfWork.Repository<Student>().GetAllAsync()).ToList();

        var result = new List<AttendanceDto>();
        foreach (var enrollment in enrollments)
        {
            var student = students.FirstOrDefault(s => s.Id == enrollment.StudentId);
            if (student == null) continue;

            var user = users.FirstOrDefault(u => u.Id == student.UserId);
            var studentName = user != null ? $"{user.FirstName} {user.LastName}".Trim() : student.StudentId;

            attendanceDict.TryGetValue(student.Id, out var att);
            result.Add(new AttendanceDto
            {
                Id = att?.Id ?? Guid.Empty,
                CourseId = courseId,
                StudentId = student.Id,
                StudentCode = student.StudentId,
                StudentName = studentName,
                Date = targetDate,
                Status = att?.Status ?? "Present",
                Notes = att?.Notes
            });
        }

        return result;
    }

    public async Task<bool> SaveAttendanceAsync(Guid courseId, DateTime date, IEnumerable<AttendanceSaveItemDto> records)
    {
        var targetDate = date.Date;
        var existingAttendances = (await _unitOfWork.Repository<Attendance>()
            .FindAsync(a => a.CourseId == courseId && a.Date.Date == targetDate)).ToList();

        var attRepo = _unitOfWork.Repository<Attendance>();

        foreach (var record in records)
        {
            var existing = existingAttendances.FirstOrDefault(a => a.StudentId == record.StudentId);
            if (existing != null)
            {
                existing.Status = record.Status;
                existing.Notes = record.Notes;
                attRepo.Update(existing);
            }
            else
            {
                await attRepo.AddAsync(new Attendance
                {
                    CourseId = courseId,
                    StudentId = record.StudentId,
                    Date = targetDate,
                    Status = record.Status,
                    Notes = record.Notes
                });
            }
        }

        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<IEnumerable<StudentAttendanceHistoryDto>> GetStudentAttendanceHistoryAsync(string userId)
    {
        var students = await _unitOfWork.Repository<Student>().FindAsync(s => s.UserId == userId);
        var student = students.FirstOrDefault();
        if (student == null) return new List<StudentAttendanceHistoryDto>();

        var attendances = await _unitOfWork.Repository<Attendance>().FindAsync(a => a.StudentId == student.Id);
        var courses = (await _unitOfWork.Repository<Course>().GetAllAsync()).ToList();

        var result = new List<StudentAttendanceHistoryDto>();
        foreach (var att in attendances.OrderByDescending(a => a.Date))
        {
            var course = courses.FirstOrDefault(c => c.Id == att.CourseId);
            result.Add(new StudentAttendanceHistoryDto
            {
                CourseCode = course?.Code ?? "N/A",
                CourseTitle = course?.Title ?? "N/A",
                Date = att.Date,
                Status = att.Status,
                Notes = att.Notes
            });
        }

        return result;
    }
}
