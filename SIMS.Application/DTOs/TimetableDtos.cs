namespace SIMS.Application.DTOs;

public class TimetableItemDto
{
    public Guid CourseId { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string DayOfWeek { get; set; } = string.Empty; // Monday, Tuesday, ... Sunday
    public int DayIndex { get; set; } // 1 (Mon) to 7 (Sun)
    public string TimeSlot { get; set; } = string.Empty; // e.g. "07:30 - 09:45 (Ca 1)"
    public string Room { get; set; } = string.Empty; // e.g. "Phòng A1-203"
    public string InstructorOrStudent { get; set; } = string.Empty;
}
