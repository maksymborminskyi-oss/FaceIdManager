using FaceIdManager.Api.Data;
using FaceIdManager.Api.DTOs.AccessPoints;
using FaceIdManager.Api.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FaceIdManager.Api.Controllers;

[ApiController]
[Route("api/access-points")]
public class AccessPointsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public AccessPointsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // GET: api/access-points
    [HttpGet]
    public async Task<ActionResult<List<AccessPointResponse>>> GetAccessPoints()
    {
        var accessPoints = await _dbContext.AccessPoints
            .AsNoTracking()
            .Select(a => new AccessPointResponse
            {
                Id = a.Id,
                Name = a.Name,
                Location = a.Location,
                Description = a.Description,
                IsActive = a.IsActive,
                CreatedAt = a.CreatedAt,
                FloorNumber = a.FloorNumber,
                PositionX = a.PositionX,
                PositionZ = a.PositionZ,
                RotationY = a.RotationY,
            })
            .ToListAsync();

        return Ok(accessPoints);
    }

    // GET: api/access-points/{id}
    [HttpGet("{id:long}")]
    public async Task<ActionResult<AccessPointResponse>> GetAccessPointById(long id)
    {
        var accessPoint = await _dbContext.AccessPoints
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new AccessPointResponse
            {
                Id = a.Id,
                Name = a.Name,
                Location = a.Location,
                Description = a.Description,
                IsActive = a.IsActive,
                CreatedAt = a.CreatedAt,
                FloorNumber = a.FloorNumber,
                PositionX = a.PositionX,
                PositionZ = a.PositionZ,
                RotationY = a.RotationY,
            })
            .FirstOrDefaultAsync();

        if (accessPoint == null)
        {
            return NotFound();
        }

        return Ok(accessPoint);
    }

    // POST: api/access-points
    [HttpPost]
    public async Task<ActionResult<AccessPointResponse>> CreateAccessPoint(
        CreateAccessPointRequest request)
    {
        var nameExists = await _dbContext.AccessPoints
            .AnyAsync(a => a.Name == request.Name);

        if (nameExists)
        {
            return Conflict(new
            {
                message = $"Access point '{request.Name}' already exists."
            });
        }

        var accessPoint = new AccessPoint
        {
            Name = request.Name,
            Location = request.Location,
            Description = request.Description,
            IsActive = request.IsActive,
            FloorNumber = request.FloorNumber,
            PositionX = request.PositionX,
            PositionZ = request.PositionZ,
            RotationY = request.RotationY,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.AccessPoints.Add(accessPoint);
        await _dbContext.SaveChangesAsync();

        var response = new AccessPointResponse
        {
            Id = accessPoint.Id,
            Name = accessPoint.Name,
            Location = accessPoint.Location,
            Description = accessPoint.Description,
            IsActive = accessPoint.IsActive,
            CreatedAt = accessPoint.CreatedAt,
            FloorNumber = accessPoint.FloorNumber,
            PositionX = accessPoint.PositionX,
            PositionZ = accessPoint.PositionZ,
            RotationY = accessPoint.RotationY
        };

        return CreatedAtAction(
            nameof(GetAccessPointById),
            new { id = accessPoint.Id },
            response);
    }

    // PUT: api/access-points/{id}
    [HttpPut("{id:long}")]
    public async Task<IActionResult> UpdateAccessPoint(
        long id,
        UpdateAccessPointRequest request)
    {
        var accessPoint = await _dbContext.AccessPoints
            .FindAsync(id);

        if (accessPoint == null)
        {
            return NotFound();
        }

        var nameExists = await _dbContext.AccessPoints
            .AnyAsync(a => a.Name == request.Name && a.Id != id);

        if (nameExists)
        {
            return Conflict(new
            {
                message = $"Access point '{request.Name}' already exists."
            });
        }

        accessPoint.Name = request.Name;
        accessPoint.Location = request.Location;
        accessPoint.Description = request.Description;
        accessPoint.IsActive = request.IsActive;
        accessPoint.FloorNumber = request.FloorNumber;
        accessPoint.PositionX = request.PositionX;
        accessPoint.PositionZ = request.PositionZ;
        accessPoint.RotationY = request.RotationY;

        await _dbContext.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/access-points/{id}
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> DeleteAccessPoint(long id)
    {
        var accessPoint = await _dbContext.AccessPoints
            .FindAsync(id);

        if (accessPoint == null)
        {
            return NotFound();
        }

        var hasLogs = await _dbContext.AccessLogs
            .AnyAsync(a => a.AccessPointId == id);

        if (hasLogs)
        {
            return Conflict(new
            {
                message = "Cannot delete access point because it has associated access logs."
            });
        }

        _dbContext.AccessPoints.Remove(accessPoint);
        await _dbContext.SaveChangesAsync();

        return NoContent();
    }
}