using FaceIdManager.Api.Data;
using FaceIdManager.Api.DTOs.Dashboard;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FaceIdManager.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public DashboardController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult<DashboardResponse>> GetDashboard()
    {
        var now = DateTime.UtcNow;
        var today = now.Date;
        var tomorrow = today.AddDays(1);

        var totalUsers = await _dbContext.AppUsers
            .CountAsync();

        var activeUsers = await _dbContext.AppUsers
            .CountAsync(u => u.IsActive);

        var totalFaces = await _dbContext.Faces
            .CountAsync();

        var activeAccessPoints = await _dbContext.AccessPoints
            .CountAsync(a => a.IsActive);

        var todayLogs = _dbContext.AccessLogs
            .Where(a => a.Timestamp >= today &&
                        a.Timestamp < tomorrow);

        var todayAttempts = await todayLogs.CountAsync();

        // Status ID 1 — Confirmed.
        var successfulAttempts = await todayLogs
            .CountAsync(a => a.StatusId == 1);

        var failedAttempts = todayAttempts - successfulAttempts;

        var recentLogs = await _dbContext.AccessLogs
            .AsNoTracking()
            .OrderByDescending(a => a.Timestamp)
            .Take(10)
            .Select(a => new RecentAccessLogResponse
            {
                Id = a.Id,
                AccessPointName = a.AccessPoint.Name,
                StatusName = a.Status.Name,

                UserFullName = a.User == null
                    ? null
                    : a.User.LastName + " " +
                      a.User.FirstName + " " +
                      (a.User.MiddleName ?? ""),

                Timestamp = a.Timestamp,
                SimilarityScore = a.SimilarityScore
            })
            .ToListAsync();

        var response = new DashboardResponse
        {
            TotalUsers = totalUsers,
            ActiveUsers = activeUsers,
            TotalFaces = totalFaces,
            ActiveAccessPoints = activeAccessPoints,

            TodayAccessAttempts = todayAttempts,
            TodaySuccessfulAttempts = successfulAttempts,
            TodayFailedAttempts = failedAttempts,

            RecentLogs = recentLogs
        };

        return Ok(response);
    }
}
