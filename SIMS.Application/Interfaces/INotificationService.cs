using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface INotificationService
{
    Task<IEnumerable<UserNotificationDto>> GetUserNotificationsAsync(string userId);
    Task<int> GetUnreadCountAsync(string userId);
    Task MarkAsReadAsync(Guid notificationId);
    Task MarkAllAsReadAsync(string userId);
    Task CreateNotificationAsync(string userId, string title, string message);
}
