using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class AdminPortalService : IAdminPortalService
{
    private readonly IUnitOfWork _unitOfWork;

    public AdminPortalService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<DepartmentDto>> GetDepartmentsAsync()
    {
        var departments = (await _unitOfWork.Repository<Department>().GetAllAsync()).ToList();
        var students = await _unitOfWork.Repository<Student>().GetAllAsync();
        var faculties = await _unitOfWork.Repository<Faculty>().GetAllAsync();
        var courses = await _unitOfWork.Repository<Course>().GetAllAsync();

        return departments.Select(d => new DepartmentDto
        {
            Id = d.Id,
            Code = d.Code,
            Name = d.Name,
            Description = d.Description,
            StudentCount = students.Count(s => s.DepartmentId == d.Id),
            FacultyCount = faculties.Count(f => f.DepartmentId == d.Id),
            CourseCount = courses.Count(c => c.DepartmentId == d.Id)
        });
    }

    public async Task<DepartmentDto?> GetDepartmentByIdAsync(Guid id)
    {
        return (await GetDepartmentsAsync()).FirstOrDefault(d => d.Id == id);
    }

    public async Task<bool> CreateDepartmentAsync(CreateDepartmentDto dto)
    {
        var departments = await _unitOfWork.Repository<Department>().GetAllAsync();
        if (departments.Any(d => d.Code.Equals(dto.Code, StringComparison.OrdinalIgnoreCase)))
            return false;

        await _unitOfWork.Repository<Department>().AddAsync(new Department
        {
            Code = dto.Code.Trim().ToUpperInvariant(),
            Name = dto.Name.Trim(),
            Description = dto.Description.Trim()
        });
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<bool> UpdateDepartmentAsync(UpdateDepartmentDto dto)
    {
        var department = await _unitOfWork.Repository<Department>().GetByIdAsync(dto.Id);
        if (department == null) return false;

        var departments = await _unitOfWork.Repository<Department>().GetAllAsync();
        if (departments.Any(d => d.Id != dto.Id && d.Code.Equals(dto.Code, StringComparison.OrdinalIgnoreCase)))
            return false;

        department.Code = dto.Code.Trim().ToUpperInvariant();
        department.Name = dto.Name.Trim();
        department.Description = dto.Description.Trim();
        _unitOfWork.Repository<Department>().Update(department);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<bool> DeleteDepartmentAsync(Guid id)
    {
        var department = await _unitOfWork.Repository<Department>().GetByIdAsync(id);
        if (department == null) return false;

        var students = await _unitOfWork.Repository<Student>().GetAllAsync();
        var faculties = await _unitOfWork.Repository<Faculty>().GetAllAsync();
        var courses = await _unitOfWork.Repository<Course>().GetAllAsync();
        if (students.Any(s => s.DepartmentId == id) || faculties.Any(f => f.DepartmentId == id) || courses.Any(c => c.DepartmentId == id))
            return false;

        await _unitOfWork.Repository<Department>().SoftDeleteAsync(department);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<IEnumerable<FacultyDto>> GetFacultiesAsync()
    {
        var faculties = (await _unitOfWork.Repository<Faculty>().GetAllAsync()).ToList();
        var departments = (await _unitOfWork.Repository<Department>().GetAllAsync()).ToList();
        var courses = await _unitOfWork.Repository<Course>().GetAllAsync();
        var users = (await _unitOfWork.Repository<AppUser>().GetAllAsync()).ToList();

        return faculties.Select(f =>
        {
            var user = users.FirstOrDefault(u => u.Id == f.UserId);
            var displayName = user is null ? "Chưa liên kết tài khoản" : $"{f.Title} {user.FirstName} {user.LastName}".Trim();
            return new FacultyDto
            {
                Id = f.Id,
                UserId = f.UserId ?? string.Empty,
                FacultyId = f.FacultyId,
                FullName = displayName,
                Title = f.Title,
                Email = user?.Email ?? "—",
                DepartmentId = f.DepartmentId,
                DepartmentName = departments.FirstOrDefault(d => d.Id == f.DepartmentId)?.Name ?? "Chưa phân khoa",
                AssignedCourseCount = courses.Count(c => c.AssignedFacultyId == f.Id),
                HireDate = f.HireDate
            };
        });
    }

    public async Task<FacultyDto?> GetFacultyByIdAsync(Guid id)
    {
        return (await GetFacultiesAsync()).FirstOrDefault(f => f.Id == id);
    }

    public async Task<bool> CreateFacultyAsync(CreateFacultyDto dto)
    {
        var faculties = await _unitOfWork.Repository<Faculty>().GetAllAsync();
        if (faculties.Any(f => f.FacultyId.Equals(dto.FacultyId, StringComparison.OrdinalIgnoreCase)))
            return false;

        var user = (await _unitOfWork.Repository<AppUser>().GetAllAsync())
            .FirstOrDefault(u => u.Email != null && u.Email.Equals(dto.Email, StringComparison.OrdinalIgnoreCase));
        if (user == null) return false;

        await _unitOfWork.Repository<Faculty>().AddAsync(new Faculty
        {
            UserId = user.Id,
            FacultyId = dto.FacultyId.Trim(),
            Title = dto.Title.Trim(),
            DepartmentId = dto.DepartmentId,
            HireDate = dto.HireDate
        });
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<bool> UpdateFacultyAsync(UpdateFacultyDto dto)
    {
        var faculty = await _unitOfWork.Repository<Faculty>().GetByIdAsync(dto.Id);
        if (faculty == null) return false;

        faculty.Title = dto.Title.Trim();
        faculty.DepartmentId = dto.DepartmentId;
        faculty.HireDate = dto.HireDate;
        _unitOfWork.Repository<Faculty>().Update(faculty);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<bool> DeleteFacultyAsync(Guid id)
    {
        var faculty = await _unitOfWork.Repository<Faculty>().GetByIdAsync(id);
        if (faculty == null) return false;

        var courses = await _unitOfWork.Repository<Course>().GetAllAsync();
        if (courses.Any(c => c.AssignedFacultyId == id)) return false;

        await _unitOfWork.Repository<Faculty>().SoftDeleteAsync(faculty);
        return await _unitOfWork.CompleteAsync() > 0;
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync()
    {
        var students = await _unitOfWork.Repository<Student>().GetAllAsync();
        var courses = await _unitOfWork.Repository<Course>().GetAllAsync();
        var faculties = await _unitOfWork.Repository<Faculty>().GetAllAsync();
        var departments = await _unitOfWork.Repository<Department>().GetAllAsync();
        var enrollments = await _unitOfWork.Repository<Enrollment>().GetAllAsync();
        var semesters = await _unitOfWork.Repository<Semester>().GetAllAsync();
        var activeSemesterIds = semesters.Where(s => s.IsActive).Select(s => s.Id).ToHashSet();

        return new DashboardStatsDto
        {
            TotalStudents = students.Count(),
            TotalCourses = courses.Count(),
            TotalFaculties = faculties.Count(),
            TotalDepartments = departments.Count(),
            ActiveEnrollments = enrollments.Count(e => activeSemesterIds.Contains(e.SemesterId))
        };
    }

    public async Task<AdminDashboardAnalyticsDto> GetDashboardAnalyticsAsync()
    {
        var departments = (await _unitOfWork.Repository<Department>().GetAllAsync()).ToList();
        var students = (await _unitOfWork.Repository<Student>().GetAllAsync()).ToList();
        var enrollments = (await _unitOfWork.Repository<Enrollment>().GetAllAsync()).ToList();
        var semesters = (await _unitOfWork.Repository<Semester>().GetAllAsync()).ToList();

        var deptCounts = departments.Select(d => new DepartmentStudentCountDto
        {
            DepartmentName = d.Name,
            StudentCount = students.Count(s => s.DepartmentId == d.Id)
        }).ToList();

        var gradeDist = new GradeDistributionDto();
        foreach (var e in enrollments.Where(e => e.Grade.HasValue))
        {
            var g = e.Grade!.Value;
            if (g >= 8.5) gradeDist.CountA++;
            else if (g >= 7.0) gradeDist.CountB++;
            else if (g >= 5.5) gradeDist.CountC++;
            else if (g >= 4.0) gradeDist.CountD++;
            else gradeDist.CountF++;
        }

        var semCounts = semesters.Select(sem => new SemesterEnrollmentCountDto
        {
            SemesterName = sem.Name,
            EnrollmentCount = enrollments.Count(e => e.SemesterId == sem.Id)
        }).ToList();

        return new AdminDashboardAnalyticsDto
        {
            DepartmentStudentCounts = deptCounts,
            GradeDistribution = gradeDist,
            SemesterEnrollmentCounts = semCounts
        };
    }
}
