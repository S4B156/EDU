using EDU.Data;
using EDU.Models;
using EDU.Models.Dtos;
using EDU.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace EDU.Services;

public class NotificationsService(AppDbContext db) : INotifications
{
    public async Task<NotificationListResponse> GetMyAsync(Guid userId, bool unreadOnly, int skip, int take)
    {
        skip = Math.Max(skip, 0);
        take = Math.Clamp(take, 1, 100);

        var query = db.Notifications
            .AsNoTracking()
            .Where(n => n.RecipientId == userId);

        if (unreadOnly)
            query = query.Where(n => !n.Read);

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(n => n.CreatedAt)
            .Skip(skip)
            .Take(take)
            .Select(n => new NotificationResponse
            {
                Id = n.Id,
                BugId = n.BugId,
                Message = n.Message,
                Read = n.Read,
                CreatedAt = n.CreatedAt
            })
            .ToListAsync();

        return new NotificationListResponse { Total = total, Items = items };
    }

    public Task<int> CountUnreadAsync(Guid userId) =>
        db.Notifications.CountAsync(n => n.RecipientId == userId && !n.Read);

    public async Task<NotificationOperationStatus> MarkAsReadAsync(Guid userId, Guid notificationId)
    {
        var notification = await db.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.RecipientId == userId);

        if (notification == null)
            return NotificationOperationStatus.NotFound;

        notification.MarkAsRead();
        await db.SaveChangesAsync();

        return NotificationOperationStatus.Success;
    }

    public Task<int> MarkAllAsReadAsync(Guid userId) =>
        db.Notifications
            .Where(n => n.RecipientId == userId && !n.Read)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.Read, true));

    public async Task<Guid> CreateAsync(Guid recipientId, Guid? bugId, string message)
    {
        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            RecipientId = recipientId,
            BugId = bugId,
            Message = message,
            Read = false,
            CreatedAt = DateTime.UtcNow
        };

        db.Notifications.Add(notification);
        await db.SaveChangesAsync();

        return notification.Id;
    }
}
