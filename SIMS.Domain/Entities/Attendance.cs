namespace SIMS.Domain.Entities;

public class Attendance : BaseEntity
{
    public Guid CourseId { get; set; }
    public Guid StudentId { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public string Status { get; set; } = "Present"; // Present, Absent, Late
    public string? Notes { get; set; }

    // Navigation properties
    public virtual Course? Course { get; set; }
    public virtual Student? Student { get; set; }
}
