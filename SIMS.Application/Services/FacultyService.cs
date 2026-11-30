using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class FacultyService : IFacultyService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEmailService? _emailService;

    public FacultyService(IUnitOfWork unitOfWork, IEmailService? emailService = null)
    {
        _unitOfWork = unitOfWork;
        _emailService = emailService;
    }

    public async Task<IEnumerable<Course>> GetAssignedCoursesAsync(string userId)
    {
        var faculties = await _unitOfWork.Repository<Faculty>().FindAsync(f => f.UserId == userId);
        var faculty = faculties.FirstOrDefault();
        
        if (faculty == null) return new List<Course>();

        var courses = await _unitOfWork.Repository<Course>().FindAsync(c => c.AssignedFacultyId == faculty.Id);
        return courses;
    }

    public async Task<Course?> GetCourseByIdAsync(Guid courseId)
    {
        return await _unitOfWork.Repository<Course>().GetByIdAsync(courseId);
    }

    public async Task<IEnumerable<CourseGradeDto>> GetCourseGradesAsync(Guid courseId)
    {
        var enrollments = await _unitOfWork.Repository<Enrollment>().FindAsync(e => e.CourseId == courseId);
        var result = new List<CourseGradeDto>();

        foreach (var enrollment in enrollments)
        {
            var student = await _unitOfWork.Repository<Student>().GetByIdAsync(enrollment.StudentId);
            if (student != null)
            {
                result.Add(new CourseGradeDto
                {
                    EnrollmentId = enrollment.Id,
                    StudentId = student.Id,
                    StudentCode = student.StudentId,
                    StudentName = "Student " + student.StudentId, // Placeholder because we don't eager load AppUser in Generic Repo yet
                    Grade = enrollment.Grade
                });
            }
        }

        return result;
    }

    public async Task UpdateGradesAsync(IEnumerable<CourseGradeUpdateDto> updates)
    {
        foreach (var update in updates)
        {
            var enrollment = await _unitOfWork.Repository<Enrollment>().GetByIdAsync(update.EnrollmentId);
            if (enrollment != null)
            {
                enrollment.Grade = update.Grade;
                _unitOfWork.Repository<Enrollment>().Update(enrollment);

                var studentRepo = _unitOfWork.Repository<Student>();
                if (studentRepo != null)
                {
                    var student = await studentRepo.GetByIdAsync(enrollment.StudentId);
                    if (student?.UserId != null && _emailService != null)
                    {
                        var userRepo = _unitOfWork.Repository<AppUser>();
                        if (userRepo != null)
                        {
                            var users = await userRepo.FindAsync(u => u.Id == student.UserId);
                            var user = users?.FirstOrDefault();
                            if (user?.Email != null)
                            {
                                var courseRepo = _unitOfWork.Repository<Course>();
                                var course = courseRepo != null ? await courseRepo.GetByIdAsync(enrollment.CourseId) : null;
                                await _emailService.SendEmailAsync(user.Email, "Cập nhật điểm số học tập", $"Điểm môn học {course?.Code} ({course?.Title}) của bạn đã được cập nhật thành: {update.Grade?.ToString("0.0") ?? "—"}.");
                            }
                        }
                    }
                }
            }
        }
        await _unitOfWork.CompleteAsync();
    }

    public async Task<FacultyDashboardDto?> GetDashboardAsync(string userId)
    {
        var faculties = await _unitOfWork.Repository<Faculty>().FindAsync(f => f.UserId == userId);
        var faculty = faculties.FirstOrDefault();
        if (faculty == null) return null;

        var department = await _unitOfWork.Repository<Department>().GetByIdAsync(faculty.DepartmentId);
        var user = (await _unitOfWork.Repository<AppUser>().GetAllAsync()).FirstOrDefault(u => u.Id == faculty.UserId);
        var courses = (await _unitOfWork.Repository<Course>().FindAsync(c => c.AssignedFacultyId == faculty.Id)).ToList();
        var enrollments = await _unitOfWork.Repository<Enrollment>().GetAllAsync();
        var courseIds = courses.Select(c => c.Id).ToHashSet();
        var classEnrollments = enrollments.Where(e => courseIds.Contains(e.CourseId)).ToList();

        return new FacultyDashboardDto
        {
            FullName = user is null ? faculty.FacultyId : $"{faculty.Title} {user.FirstName} {user.LastName}".Trim(),
            FacultyId = faculty.FacultyId,
            DepartmentName = department?.Name ?? "N/A",
            TeachingCourseCount = courses.Count,
            StudentCount = classEnrollments.Select(e => e.StudentId).Distinct().Count(),
            GradedStudentCount = classEnrollments.Count(e => e.Grade.HasValue),
            PendingGradeCount = classEnrollments.Count(e => !e.Grade.HasValue)
        };
    }
}
