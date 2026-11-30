namespace SIMS.Domain.Entities;

public class Announcement : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string CreatedByUserId { get; set; } = string.Empty;
    /// <summary>null = tất cả, "Student", "Faculty"</summary>
    public string? TargetRole { get; set; }
    public bool IsPinned { get; set; }
    public virtual AppUser? CreatedBy { get; set; }
}
