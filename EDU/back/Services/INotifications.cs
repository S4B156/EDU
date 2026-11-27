using EDU.Models.Dtos;

namespace EDU.Services;

public enum NotificationOperationStatus
{
    Success,
    NotFound
}

public interface INotifications
{
    Task<NotificationListResponse> GetMyAsync(Guid userId, bool unreadOnly, int skip, int take);
    Task<int> CountUnreadAsync(Guid userId);
    Task<NotificationOperationStatus> MarkAsReadAsync(Guid userId, Guid notificationId);
    Task<int> MarkAllAsReadAsync(Guid userId);
    Task<Guid> CreateAsync(Guid recipientId, Guid? bugId, string message);
}
