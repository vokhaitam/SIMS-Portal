using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class DepartmentDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public int FacultyCount { get; set; }
    public int CourseCount { get; set; }
}

public class CreateDepartmentDto
{
    [Required, StringLength(20)]
    public string Code { get; set; } = string.Empty;
    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;
}

public class UpdateDepartmentDto : CreateDepartmentDto
{
    public Guid Id { get; set; }
}

public class FacultyDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string FacultyId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public Guid DepartmentId { get; set; }
    public int AssignedCourseCount { get; set; }
    public DateTime HireDate { get; set; }
}

public class CreateFacultyDto
{
    [Required, StringLength(30)]
    public string FacultyId { get; set; } = string.Empty;
    [Required, StringLength(80)]
    public string FirstName { get; set; } = string.Empty;
    [Required, StringLength(80)]
    public string LastName { get; set; } = string.Empty;
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
    [StringLength(30)]
    public string Title { get; set; } = "Dr";
    [Required]
    public Guid DepartmentId { get; set; }
    [DataType(DataType.Date)]
    public DateTime HireDate { get; set; } = DateTime.Today;
    [Required, StringLength(100, MinimumLength = 6)]
    public string Password { get; set; } = string.Empty;
}

public class UpdateFacultyDto
{
    public Guid Id { get; set; }
    [Required, StringLength(80)]
    public string FirstName { get; set; } = string.Empty;
    [Required, StringLength(80)]
    public string LastName { get; set; } = string.Empty;
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
    [StringLength(30)]
    public string Title { get; set; } = string.Empty;
    [Required]
    public Guid DepartmentId { get; set; }
    [DataType(DataType.Date)]
    public DateTime HireDate { get; set; }
}

public class DashboardStatsDto
{
    public int TotalStudents { get; set; }
    public int TotalCourses { get; set; }
    public int TotalFaculties { get; set; }
    public int TotalDepartments { get; set; }
    public int ActiveEnrollments { get; set; }
}

public class FacultyDashboardDto
{
    public string FullName { get; set; } = string.Empty;
    public string FacultyId { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int TeachingCourseCount { get; set; }
    public int StudentCount { get; set; }
    public int GradedStudentCount { get; set; }
    public int PendingGradeCount { get; set; }
}

public class StudentDashboardDto
{
    public string FullName { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int EnrolledCourseCount { get; set; }
    public int CompletedCourseCount { get; set; }
    public int EarnedCredits { get; set; }
    public double? AverageGrade { get; set; }
    public double? Cpa4 { get; set; }
    public string AcademicClassification { get; set; } = "Chưa xếp loại";
}

public class AdminDashboardAnalyticsDto
{
    public List<DepartmentStudentCountDto> DepartmentStudentCounts { get; set; } = new();
    public GradeDistributionDto GradeDistribution { get; set; } = new();
    public List<SemesterEnrollmentCountDto> SemesterEnrollmentCounts { get; set; } = new();
}

public class DepartmentStudentCountDto
{
    public string DepartmentName { get; set; } = string.Empty;
    public int StudentCount { get; set; }
}

public class GradeDistributionDto
{
    public int CountA { get; set; }
    public int CountB { get; set; }
    public int CountC { get; set; }
    public int CountD { get; set; }
    public int CountF { get; set; }
}

public class SemesterEnrollmentCountDto
{
    public string SemesterName { get; set; } = string.Empty;
    public int EnrollmentCount { get; set; }
}
