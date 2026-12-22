using Microsoft.AspNetCore.Authorization;
using FaceIdManager.Api.Data;
using FaceIdManager.Api.DTOs.AccessLogStatuses;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace FaceIdManager.Api.Controllers;

[ApiController]
[Route("api/access-log-statuses")]
public class AccessLogStatusesController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public AccessLogStatusesController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // GET: api/access-log-statuses
    [HttpGet]
    [Authorize(Policy = "AdminOrOperator")]
    public async Task<ActionResult<List<AccessLogStatusResponse>>> GetAccessLogStatuses()
    {
        var statuses = await _dbContext.AccessLogStatuses
            .AsNoTracking()
            .Select(s => new AccessLogStatusResponse
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description
            })
            .ToListAsync();

        return Ok(statuses);
    }

    // GET: api/access-log-statuses/{id}
    [HttpGet("{id:int}")]
    [Authorize(Policy = "AdminOrOperator")]
    public async Task<ActionResult<AccessLogStatusResponse>> GetAccessLogStatusById(short id)
    {
        var status = await _dbContext.AccessLogStatuses
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new AccessLogStatusResponse
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description
            })
            .FirstOrDefaultAsync();

        if (status == null)
        {
            return NotFound(new
            {
                message = $"Access log status with ID {id} not found."
            });
        }

        return Ok(status);
    }
}