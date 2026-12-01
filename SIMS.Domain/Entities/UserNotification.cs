namespace SIMS.Domain.Entities;

public class UserNotification : BaseEntity
{
    public string UserId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; } = false;

    public virtual AppUser? User { get; set; }
}
