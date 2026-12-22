using FaceIdManager.Api.Data;
using FaceIdManager.Api.DTOs.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FaceIdManager.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize(Roles = "Admin")]
public class NotificationsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public NotificationsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    private long? GetAccountId()
    {
        var value = User.FindFirst("account_id")?.Value;

        return long.TryParse(value, out var id) ? id : null;
    }

    [HttpGet]
    public async Task<ActionResult<List<NotificationResponse>>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        var accountId = GetAccountId();

        if (accountId is null)
            return Unauthorized();

        var notifications = await _dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.AccountId == accountId.Value)
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new NotificationResponse
            {
                Id = n.Id,
                RelatedUserId = n.RelatedUserId,
                Type = n.Type,
                Title = n.Title,
                Message = n.Message,
                IsRead = n.IsRead,
                CreatedAt = n.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(notifications);
    }

    [HttpGet("unread-count")]
    public async Task<ActionResult<int>> GetUnreadCountAsync(
        CancellationToken cancellationToken)
    {
        var accountId = GetAccountId();

        if (accountId is null)
            return Unauthorized();

        var count = await _dbContext.Notifications
            .CountAsync(
                n => n.AccountId == accountId.Value && !n.IsRead,
                cancellationToken);

        return Ok(count);
    }

    [HttpPatch("{id:long}/read")]
    public async Task<IActionResult> MarkAsReadAsync(
        long id,
        CancellationToken cancellationToken)
    {
        var accountId = GetAccountId();

        if (accountId is null)
            return Unauthorized();

        var notification = await _dbContext.Notifications
            .FirstOrDefaultAsync(
                n => n.Id == id && n.AccountId == accountId.Value,
                cancellationToken);

        if (notification is null)
            return NotFound();

        notification.IsRead = true;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    [HttpPatch("read-all")]
    public async Task<IActionResult> MarkAllAsReadAsync(
        CancellationToken cancellationToken)
    {
        var accountId = GetAccountId();

        if (accountId is null)
            return Unauthorized();

        await _dbContext.Notifications
            .Where(n => n.AccountId == accountId.Value && !n.IsRead)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(n => n.IsRead, true),
                cancellationToken);

        return NoContent();
    }
}
