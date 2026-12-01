using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class GradeAppealService : IGradeAppealService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService? _notificationService;

    public GradeAppealService(IUnitOfWork unitOfWork, INotificationService? notificationService = null)
    {
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
    }

    public async Task<IEnumerable<GradeAppealDto>> GetAllAppealsAsync()
    {
        var appeals = await _unitOfWork.Repository<GradeAppeal>().GetAllAsync();
        return await MapToDtosAsync(appeals);
    }

    public async Task<IEnumerable<GradeAppealDto>> GetAppealsByStudentAsync(string userId)
    {
        var students = await _unitOfWork.Repository<Student>().FindAsync(s => s.UserId == userId);
        var student = students.FirstOrDefault();
        if (student == null) return new List<GradeAppealDto>();

        var appeals = await _unitOfWork.Repository<GradeAppeal>().FindAsync(a => a.StudentId == student.Id);
        return await MapToDtosAsync(appeals);
    }

    public async Task<IEnumerable<GradeAppealDto>> GetAppealsByFacultyAsync(string userId)
    {
        var faculties = await _unitOfWork.Repository<Faculty>().FindAsync(f => f.UserId == userId);
        var faculty = faculties.FirstOrDefault();
        if (faculty == null) return new List<GradeAppealDto>();

        var facultyCourses = await _unitOfWork.Repository<Course>().FindAsync(c => c.AssignedFacultyId == faculty.Id);
        var courseIds = facultyCourses.Select(c => c.Id).ToHashSet();

        var appeals = await _unitOfWork.Repository<GradeAppeal>().FindAsync(a => courseIds.Contains(a.CourseId));
        return await MapToDtosAsync(appeals);
    }

    public async Task<GradeAppealDto?> GetByIdAsync(Guid id)
    {
        var appeal = await _unitOfWork.Repository<GradeAppeal>().GetByIdAsync(id);
        if (appeal == null) return null;
        var list = await MapToDtosAsync(new[] { appeal });
        return list.FirstOrDefault();
    }

    public async Task<bool> CreateAppealAsync(CreateGradeAppealDto dto, string userId)
    {
        var students = await _unitOfWork.Repository<Student>().FindAsync(s => s.UserId == userId);
        var student = students.FirstOrDefault();
        if (student == null) return false;

        // Verify enrollment
        var enrollments = await _unitOfWork.Repository<Enrollment>().FindAsync(e => e.StudentId == student.Id && e.CourseId == dto.CourseId);
        if (!enrollments.Any()) return false;

        // Check if already appealed for this course
        var existing = await _unitOfWork.Repository<GradeAppeal>().FindAsync(a => a.StudentId == student.Id && a.CourseId == dto.CourseId && a.Status == GradeAppealStatus.Pending);
        if (existing.Any()) return false;

        var appeal = new GradeAppeal
        {
            StudentId = student.Id,
            CourseId = dto.CourseId,
            Reason = dto.Reason.Trim(),
            Status = GradeAppealStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Repository<GradeAppeal>().AddAsync(appeal);
        var success = await _unitOfWork.CompleteAsync() > 0;

        if (success && _notificationService != null)
        {
            var course = await _unitOfWork.Repository<Course>().GetByIdAsync(dto.CourseId);
            await _notificationService.CreateNotificationAsync(userId, "Đã gửi đơn phúc khảo", $"Đơn phúc khảo môn {course?.Code ?? ""} đã được gửi thành công và đang chờ xét duyệt.");
        }

        return success;
    }

    public async Task<bool> ResolveAppealAsync(ResolveGradeAppealDto dto)
    {
        var appeal = await _unitOfWork.Repository<GradeAppeal>().GetByIdAsync(dto.Id);
        if (appeal == null) return false;

        if (!Enum.TryParse<GradeAppealStatus>(dto.Status, true, out var status))
        {
            return false;
        }

        appeal.Status = status;
        appeal.FacultyResponse = dto.FacultyResponse?.Trim();
        appeal.UpdatedAt = DateTime.UtcNow;

        _unitOfWork.Repository<GradeAppeal>().Update(appeal);
        var success = await _unitOfWork.CompleteAsync() > 0;

        if (success && _notificationService != null)
        {
            var student = await _unitOfWork.Repository<Student>().GetByIdAsync(appeal.StudentId);
            if (student?.UserId != null)
            {
                var course = await _unitOfWork.Repository<Course>().GetByIdAsync(appeal.CourseId);
                var statusText = status == GradeAppealStatus.Approved ? "ĐÃ DUYỆT" : "TỪ CHỐI";
                await _notificationService.CreateNotificationAsync(student.UserId, $"Kết quả phúc khảo: {statusText}", $"Đơn phúc khảo môn {course?.Code} của bạn đã có kết quả: {statusText}. Phản hồi: {appeal.FacultyResponse ?? "Không có"}");
            }
        }

        return success;
    }

    public async Task<IEnumerable<CourseDto>> GetEnrolledCoursesForStudentAsync(string userId)
    {
        var students = await _unitOfWork.Repository<Student>().FindAsync(s => s.UserId == userId);
        var student = students.FirstOrDefault();
        if (student == null) return new List<CourseDto>();

        var enrollments = await _unitOfWork.Repository<Enrollment>().FindAsync(e => e.StudentId == student.Id);
        var courseIds = enrollments.Select(e => e.CourseId).ToList();

        var courses = await _unitOfWork.Repository<Course>().GetAllAsync();
        var departments = await _unitOfWork.Repository<Department>().GetAllAsync();
        var faculties = await _unitOfWork.Repository<Faculty>().GetAllAsync();
        var users = await _unitOfWork.Repository<AppUser>().GetAllAsync();

        return courses
            .Where(c => courseIds.Contains(c.Id))
            .Select(c =>
            {
                var dept = departments.FirstOrDefault(d => d.Id == c.DepartmentId);
                var fac = faculties.FirstOrDefault(f => f.Id == c.AssignedFacultyId);
                var facUser = users.FirstOrDefault(u => u.Id == fac?.UserId);
                return new CourseDto
                {
                    Id = c.Id,
                    Code = c.Code,
                    Title = c.Title,
                    Credits = c.Credits,
                    DepartmentName = dept?.Name ?? "N/A",
                    AssignedFacultyName = facUser != null ? $"{facUser.FirstName} {facUser.LastName}".Trim() : "Chưa phân công"
                };
            });
    }

    private async Task<IEnumerable<GradeAppealDto>> MapToDtosAsync(IEnumerable<GradeAppeal> appeals)
    {
        var students = await _unitOfWork.Repository<Student>().GetAllAsync();
        var users = await _unitOfWork.Repository<AppUser>().GetAllAsync();
        var courses = await _unitOfWork.Repository<Course>().GetAllAsync();

        return appeals.Select(a =>
        {
            var student = students.FirstOrDefault(s => s.Id == a.StudentId);
            var user = student != null ? users.FirstOrDefault(u => u.Id == student.UserId) : null;
            var studentName = user != null ? $"{user.FirstName} {user.LastName}".Trim() : (student?.StudentId ?? "N/A");
            var course = courses.FirstOrDefault(c => c.Id == a.CourseId);
            return new GradeAppealDto
            {
                Id = a.Id,
                StudentId = a.StudentId,
                StudentName = studentName,
                StudentCode = student != null ? student.StudentId : "N/A",
                CourseId = a.CourseId,
                CourseCode = course != null ? course.Code : "N/A",
                CourseTitle = course != null ? course.Title : "N/A",
                Reason = a.Reason,
                Status = a.Status.ToString(),
                FacultyResponse = a.FacultyResponse,
                CreatedAt = a.CreatedAt
            };
        }).OrderByDescending(a => a.CreatedAt);
    }
}
