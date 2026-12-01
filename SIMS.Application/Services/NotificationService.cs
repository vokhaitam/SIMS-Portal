using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _unitOfWork;

    public NotificationService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<UserNotificationDto>> GetUserNotificationsAsync(string userId)
    {
        var notifications = await _unitOfWork.Repository<UserNotification>().FindAsync(n => n.UserId == userId);
        return notifications
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new UserNotificationDto
            {
                Id = n.Id,
                Title = n.Title,
                Message = n.Message,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt
            });
    }

    public async Task<int> GetUnreadCountAsync(string userId)
    {
        var notifications = await _unitOfWork.Repository<UserNotification>().FindAsync(n => n.UserId == userId && !n.IsRead);
        return notifications.Count();
    }

    public async Task MarkAsReadAsync(Guid notificationId)
    {
        var notification = await _unitOfWork.Repository<UserNotification>().GetByIdAsync(notificationId);
        if (notification != null && !notification.IsRead)
        {
            notification.IsRead = true;
            _unitOfWork.Repository<UserNotification>().Update(notification);
            await _unitOfWork.CompleteAsync();
        }
    }

    public async Task MarkAllAsReadAsync(string userId)
    {
        var unread = await _unitOfWork.Repository<UserNotification>().FindAsync(n => n.UserId == userId && !n.IsRead);
        foreach (var n in unread)
        {
            n.IsRead = true;
            _unitOfWork.Repository<UserNotification>().Update(n);
        }
        if (unread.Any())
        {
            await _unitOfWork.CompleteAsync();
        }
    }

    public async Task CreateNotificationAsync(string userId, string title, string message)
    {
        var notification = new UserNotification
        {
            UserId = userId,
            Title = title.Trim(),
            Message = message.Trim(),
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
        await _unitOfWork.Repository<UserNotification>().AddAsync(notification);
        await _unitOfWork.CompleteAsync();
    }
}
