using EDU.Extensions;
using EDU.Models.Dtos;
using EDU.Models.Enums;
using EDU.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EDU.Controllers;

[ApiController]
[Authorize]
[Route("api/notifications")]
public class NotificationsController(INotifications notifications, IWebHostEnvironment env) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(NotificationListResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMine(
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 20) =>
        Ok(await notifications.GetMyAsync(User.GetUserId(), unreadOnly, skip, take));

    [HttpGet("unread-count")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> UnreadCount() =>
        Ok(new { count = await notifications.CountUnreadAsync(User.GetUserId()) });

    [HttpPost("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> MarkAsRead(Guid id)
    {
        var status = await notifications.MarkAsReadAsync(User.GetUserId(), id);
        return status == NotificationOperationStatus.Success
            ? NoContent()
            : NotFound(new { error = "Уведомление не найдено" });
    }

    [HttpPost("read-all")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllAsRead() =>
        Ok(new { updated = await notifications.MarkAllAsReadAsync(User.GetUserId()) });

    [HttpPost("test")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateTest()
    {
        if (!env.IsDevelopment())
            return NotFound();

        var id = await notifications.CreateAsync(User.GetUserId(), null, "Тестовое уведомление");
        return StatusCode(StatusCodes.Status201Created, new { id });
    }
}
