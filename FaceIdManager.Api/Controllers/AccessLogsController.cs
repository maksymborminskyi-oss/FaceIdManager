using FaceIdManager.Api.Data;
using FaceIdManager.Api.DTOs.AccessLogs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace FaceIdManager.Api.Controllers;

[ApiController]
[Route("api/access-logs")]
public class AccessLogsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public AccessLogsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // GET: api/access-logs/me
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<List<AccessLogResponse>>> GetMyAccessLogs()
    {
        var userIdClaim = User.FindFirst("user_id")?.Value;

        if (!long.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var accessLogs = await _dbContext.AccessLogs
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.Timestamp)
            .Select(a => new AccessLogResponse
            {
                Id = a.Id,
                AccessPointId = a.AccessPointId,
                AccessPointName = a.AccessPoint.Name,
                StatusId = a.StatusId,
                StatusName = a.Status.Name,
                UserId = a.UserId,
                UserName = a.User != null
                    ? $"{a.User.LastName} {a.User.FirstName} {a.User.MiddleName}".Trim()
                    : null,
                SimilarityScore = a.SimilarityScore,
                Timestamp = a.Timestamp
            })
            .ToListAsync();

        return Ok(accessLogs);
    }

    // GET: api/access-logs
    // GET: api/access-logs?userId=1
    // GET: api/access-logs?accessPointId=1
    // GET: api/access-logs?statusId=1
    // GET: api/access-logs?from=2026-11-01&to=2026-11-02

    [Authorize(Policy = "AdminOrOperator")]
    [HttpGet]
    public async Task<ActionResult<List<AccessLogResponse>>> GetAccessLogs(
        [FromQuery] long? userId,
        [FromQuery] long? accessPointId,
        [FromQuery] short? statusId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to)
    {
        if (from.HasValue && to.HasValue && from > to)
        {
            return BadRequest(new
            {
                message = "The 'from' date cannot be later than the 'to' date."
            });
        }

        var query = _dbContext.AccessLogs
            .AsNoTracking()
            .AsQueryable();

        if (userId.HasValue)
        {
            query = query.Where(a => a.UserId == userId.Value);
        }

        if (accessPointId.HasValue)
        {
            query = query.Where(a => a.AccessPointId == accessPointId.Value);
        }

        if (statusId.HasValue)
        {
            query = query.Where(a => a.StatusId == statusId.Value);
        }

        if (from.HasValue)
        {
            query = query.Where(a => a.Timestamp >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(a => a.Timestamp <= to.Value);
        }

        var accessLogs = await query
            .OrderByDescending(a => a.Timestamp)
            .Select(a => new AccessLogResponse
            {
                Id = a.Id,

                AccessPointId = a.AccessPointId,
                AccessPointName = a.AccessPoint.Name,

                StatusId = a.StatusId,
                StatusName = a.Status.Name,

                UserId = a.UserId,

                UserName = a.User != null
                    ? $"{a.User.LastName} {a.User.FirstName} {a.User.MiddleName}".Trim()
                    : null,

                SimilarityScore = a.SimilarityScore,

                Timestamp = a.Timestamp
            })
            .ToListAsync();

        return Ok(accessLogs);
    }

    // GET: api/access-logs/{id}
    [Authorize(Policy = "AdminOrOperator")]
    [HttpGet("{id:long}")]
    public async Task<ActionResult<AccessLogResponse>> GetAccessLogById(long id)
    {
        var accessLog = await _dbContext.AccessLogs
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new AccessLogResponse
            {
                Id = a.Id,

                AccessPointId = a.AccessPointId,
                AccessPointName = a.AccessPoint.Name,

                StatusId = a.StatusId,
                StatusName = a.Status.Name,

                UserId = a.UserId,

                UserName = a.User != null
                    ? $"{a.User.LastName} {a.User.FirstName} {a.User.MiddleName}".Trim()
                    : null,

                SimilarityScore = a.SimilarityScore,

                Timestamp = a.Timestamp
            })
            .FirstOrDefaultAsync();

        if (accessLog == null)
        {
            return NotFound();
        }

        return Ok(accessLog);
    }
}