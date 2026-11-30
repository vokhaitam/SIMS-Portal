using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class CourseService : ICourseService
{
    private readonly IUnitOfWork _unitOfWork;

    public CourseService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<CourseDto>> GetAllCoursesAsync()
    {
        var courses = await _unitOfWork.Repository<Course>().GetAllAsync();
        var depts = await _unitOfWork.Repository<Department>().GetAllAsync();
        var faculties = await _unitOfWork.Repository<Faculty>().GetAllAsync();
        var users = await _unitOfWork.Repository<AppUser>().GetAllAsync();
        var enrollments = await _unitOfWork.Repository<Enrollment>().GetAllAsync();

        return courses.Select(c =>
        {
            var faculty = faculties.FirstOrDefault(f => f.Id == c.AssignedFacultyId);
            var user = users.FirstOrDefault(u => u.Id == faculty?.UserId);
            var facultyName = faculty is null || user is null
                ? "Chưa phân công"
                : $"{faculty.Title} {user.FirstName} {user.LastName}".Trim();

            return new CourseDto
            {
                Id = c.Id,
                Code = c.Code,
                Title = c.Title,
                Credits = c.Credits,
                DepartmentName = depts.FirstOrDefault(d => d.Id == c.DepartmentId)?.Name ?? "N/A",
                AssignedFacultyName = facultyName,
                AssignedFacultyId = c.AssignedFacultyId,
                StudentCount = enrollments.Count(e => e.CourseId == c.Id)
            };
        });
    }

    public async Task<Course?> GetCourseByIdAsync(Guid id)
    {
        return await _unitOfWork.Repository<Course>().GetByIdAsync(id);
    }

    public async Task<bool> CreateCourseAsync(CreateCourseDto dto)
    {
        var course = new Course
        {
            Code = dto.Code,
            Title = dto.Title,
            Description = dto.Description,
            Credits = dto.Credits,
            DepartmentId = dto.DepartmentId,
            AssignedFacultyId = dto.AssignedFacultyId,
            PrerequisiteCourseId = dto.PrerequisiteCourseId
        };

        await _unitOfWork.Repository<Course>().AddAsync(course);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<bool> UpdateCourseAsync(UpdateCourseDto dto)
    {
        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(dto.Id);
        if (course == null) return false;

        course.Title = dto.Title;
        course.Description = dto.Description;
        course.Credits = dto.Credits;
        course.DepartmentId = dto.DepartmentId;
        course.AssignedFacultyId = dto.AssignedFacultyId;
        course.PrerequisiteCourseId = dto.PrerequisiteCourseId;

        _unitOfWork.Repository<Course>().Update(course);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<bool> DeleteCourseAsync(Guid id)
    {
        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(id);
        if (course == null) return false;

        // Soft delete: keep enrollments intact to satisfy FK constraints.
        await _unitOfWork.Repository<Course>().SoftDeleteAsync(course);
        var result = await _unitOfWork.CompleteAsync();
        return result > 0;
    }

    public async Task<IEnumerable<Department>> GetDepartmentsAsync()
    {
        return await _unitOfWork.Repository<Department>().GetAllAsync();
    }

    public async Task<IEnumerable<Faculty>> GetFacultiesAsync()
    {
        return await _unitOfWork.Repository<Faculty>().GetAllAsync();
    }

    public async Task<IEnumerable<FacultyOptionDto>> GetFacultyOptionsAsync()
    {
        var faculties = await _unitOfWork.Repository<Faculty>().GetAllAsync();
        var departments = await _unitOfWork.Repository<Department>().GetAllAsync();
        var users = await _unitOfWork.Repository<AppUser>().GetAllAsync();

        return faculties.Select(f =>
        {
            var user = users.FirstOrDefault(u => u.Id == f.UserId);
            var name = user is null ? "Chưa liên kết tài khoản" : $"{f.Title} {user.FirstName} {user.LastName}".Trim();
            return new FacultyOptionDto
            {
                Id = f.Id,
                FacultyId = f.FacultyId,
                DepartmentName = departments.FirstOrDefault(d => d.Id == f.DepartmentId)?.Name ?? "Chưa phân khoa",
                DisplayName = $"{name} ({f.FacultyId})"
            };
        });
    }

    public async Task<bool> AssignFacultyToCourseAsync(Guid courseId, Guid facultyId)
    {
        var course = await _unitOfWork.Repository<Course>().GetByIdAsync(courseId);
        if (course == null) return false;

        var faculty = await _unitOfWork.Repository<Faculty>().GetByIdAsync(facultyId);
        if (faculty == null) return false;

        course.AssignedFacultyId = facultyId;
        _unitOfWork.Repository<Course>().Update(course);
        return await _unitOfWork.CompleteAsync() > 0;
    }
}
