namespace SIMS.Domain.Entities;

public enum GradeAppealStatus
{
    Pending,
    Approved,
    Rejected
}

public class GradeAppeal : BaseEntity
{
    public Guid StudentId { get; set; }
    public Guid CourseId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public GradeAppealStatus Status { get; set; } = GradeAppealStatus.Pending;
    public string? FacultyResponse { get; set; }

    public virtual Student? Student { get; set; }
    public virtual Course? Course { get; set; }
}
