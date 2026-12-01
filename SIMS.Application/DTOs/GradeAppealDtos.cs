using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class GradeAppealDto
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string StudentCode { get; set; } = string.Empty;
    public Guid CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty; // Pending, Approved, Rejected
    public string? FacultyResponse { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateGradeAppealDto
{
    [Required]
    public Guid CourseId { get; set; }
    [Required, StringLength(1000, MinimumLength = 5)]
    public string Reason { get; set; } = string.Empty;
}

public class ResolveGradeAppealDto
{
    [Required]
    public Guid Id { get; set; }
    [Required]
    public string Status { get; set; } = string.Empty; // Approved, Rejected
    public string? FacultyResponse { get; set; }
}
