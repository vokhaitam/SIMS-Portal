using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class MyProfileDto
{
    public string StudentId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Address { get; set; } = string.Empty;
    public string? ProfileImageUrl { get; set; }
}

public class UpdateMyProfileDto
{
    [Required]
    public string FirstName { get; set; } = string.Empty;
    [Required]
    public string LastName { get; set; } = string.Empty;
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
    [DataType(DataType.Date)]
    public DateTime DateOfBirth { get; set; }
    [Required, StringLength(300)]
    public string Address { get; set; } = string.Empty;
}

public class AvailableCourseDto
{
    public Guid CourseId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string FacultyName { get; set; } = string.Empty;
    public bool IsEnrolled { get; set; }
}

public class MyGradeDto
{
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string SemesterName { get; set; } = string.Empty;
    public double? Grade { get; set; }
    public string LetterGrade { get; set; } = "-";
    public double Scale4 { get; set; } = 0.0;
    public string Status { get; set; } = "Đang học";
}
