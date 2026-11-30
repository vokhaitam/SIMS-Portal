namespace SIMS.Application.DTOs;

public class AttendanceDto
{
    public Guid Id { get; set; }
    public Guid CourseId { get; set; }
    public Guid StudentId { get; set; }
    public string StudentCode { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string Status { get; set; } = "Present"; // Present, Absent, Late
    public string? Notes { get; set; }
}

public class AttendanceSaveItemDto
{
    public Guid StudentId { get; set; }
    public string Status { get; set; } = "Present";
    public string? Notes { get; set; }
}

public class StudentAttendanceHistoryDto
{
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
}
