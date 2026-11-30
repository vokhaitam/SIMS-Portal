using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class AnnouncementDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? TargetRole { get; set; }
    public bool IsPinned { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class CreateAnnouncementDto
{
    [Required(ErrorMessage = "Tiêu đề không được để trống.")]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nội dung không được để trống.")]
    public string Content { get; set; } = string.Empty;

    public string? TargetRole { get; set; }
    public bool IsPinned { get; set; }
}
