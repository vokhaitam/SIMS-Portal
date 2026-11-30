namespace SIMS.Application.DTOs;

public class CourseGradeDto
{
    public Guid EnrollmentId { get; set; }
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public double? Grade { get; set; }
}

public class CourseGradeUpdateDto
{
    public Guid EnrollmentId { get; set; }
    public double? Grade { get; set; }
}

/// <summary>
/// Row hiển thị cho bảng "Lớp đang dạy" của giảng viên.
/// Dùng DTO có kiểu rõ ràng thay vì anonymous type để Razor không cần dynamic.
/// </summary>
public class TeachingClassRowDto
{
    public Guid CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public List<string> StudentNames { get; set; } = new();
}

/// <summary>
/// Row hiển thị cho bảng điểm của một lớp.
/// </summary>
public class CourseGradeRowDto
{
    public Guid EnrollmentId { get; set; }
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public double? Grade { get; set; }
}
