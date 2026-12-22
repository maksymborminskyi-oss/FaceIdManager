using Microsoft.AspNetCore.Authorization;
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
    [Authorize(Policy = "AdminOrOperator")]
    public async Task<ActionResult<List<AccessPointResponse>>> GetAccessPoints(
        CancellationToken cancellationToken)
    {
        var accessPoints = await _dbContext.AccessPoints
            .AsNoTracking()
            .OrderBy(a => a.Building!.Name)
            .ThenBy(a => a.FloorNumber)
            .ThenBy(a => a.Name)
            .Select(a => new AccessPointResponse
            {
                Id = a.Id,
                BuildingId = a.BuildingId,
                BuildingName = a.Building != null
                    ? a.Building.Name
                    : null,
                Code = a.Code,
                ModelNodeName = a.ModelNodeName,
                Name = a.Name,
                Location = a.Location,
                Description = a.Description,
                IsActive = a.IsActive,
                CreatedAt = a.CreatedAt,
                FloorNumber = a.FloorNumber,
                PositionX = a.PositionX,
                PositionZ = a.PositionZ,
                RotationY = a.RotationY
            })
            .ToListAsync(cancellationToken);

        return Ok(accessPoints);
    }

    // GET: api/access-points/{id}
    [HttpGet("{id:long}")]
    [Authorize(Policy = "AdminOrOperator")]
    public async Task<ActionResult<AccessPointResponse>> GetAccessPointById(
        long id,
        CancellationToken cancellationToken)
    {
        var accessPoint = await _dbContext.AccessPoints
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new AccessPointResponse
            {
                Id = a.Id,
                BuildingId = a.BuildingId,
                BuildingName = a.Building != null
                    ? a.Building.Name
                    : null,
                Code = a.Code,
                ModelNodeName = a.ModelNodeName,
                Name = a.Name,
                Location = a.Location,
                Description = a.Description,
                IsActive = a.IsActive,
                CreatedAt = a.CreatedAt,
                FloorNumber = a.FloorNumber,
                PositionX = a.PositionX,
                PositionZ = a.PositionZ,
                RotationY = a.RotationY
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (accessPoint == null)
        {
            return NotFound(new
            {
                message = "Access point was not found."
            });
        }

        return Ok(accessPoint);
    }

    // POST: api/access-points
    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<AccessPointResponse>> CreateAccessPoint(
        CreateAccessPointRequest request,
        CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();
        var location = request.Location.Trim();

        var building = await _dbContext.Buildings
            .FirstOrDefaultAsync(
                b => b.Id == request.BuildingId,
                cancellationToken);

        if (building == null)
        {
            return NotFound(new
            {
                message = "Building was not found."
            });
        }

        var codeExists = await _dbContext.AccessPoints
            .AnyAsync(
                a => a.BuildingId == request.BuildingId &&
                    a.Code != null &&
                    a.Code.ToUpper() == code,
                cancellationToken);

        if (codeExists)
        {
            return Conflict(new
            {
                message = $"Access point code '{code}' already exists in this building."
            });
        }

        var nameExists = await _dbContext.AccessPoints
            .AnyAsync(
                a => a.BuildingId == request.BuildingId &&
                    a.Name.ToLower() == name.ToLower(),
                cancellationToken);

        if (nameExists)
        {
            return Conflict(new
            {
                message = $"Access point name '{name}' already exists in this building."
            });
        }

        var accessPoint = new AccessPoint
        {
            BuildingId = building.Id,
            Code = code,
            Name = name,
            Location = location,
            Description = request.Description?.Trim(),
            IsActive = request.IsActive,
            FloorNumber = request.FloorNumber,
            PositionX = request.PositionX,
            PositionZ = request.PositionZ,
            RotationY = request.RotationY,
            ModelNodeName = request.ModelNodeName?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.AccessPoints.Add(accessPoint);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var response = new AccessPointResponse
        {
            Id = accessPoint.Id,
            BuildingId = accessPoint.BuildingId,
            BuildingName = building.Name,
            Code = accessPoint.Code,
            ModelNodeName = accessPoint.ModelNodeName,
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
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> UpdateAccessPoint(
        long id,
        UpdateAccessPointRequest request,
        CancellationToken cancellationToken)
    {
        var accessPoint = await _dbContext.AccessPoints
            .FirstOrDefaultAsync(
                a => a.Id == id,
                cancellationToken);

        if (accessPoint == null)
        {
            return NotFound(new
            {
                message = "Access point was not found."
            });
        }

        var name = request.Name.Trim();
        var location = request.Location.Trim();

        var nameExists = await _dbContext.AccessPoints
            .AnyAsync(
                a => a.BuildingId == accessPoint.BuildingId &&
                    a.Id != id &&
                    a.Name.ToLower() == name.ToLower(),
                cancellationToken);

        if (nameExists)
        {
            return Conflict(new
            {
                message = $"Access point name '{name}' already exists in this building."
            });
        }

        accessPoint.Name = name;
        accessPoint.Location = location;
        accessPoint.Description = request.Description?.Trim();
        accessPoint.IsActive = request.IsActive;
        accessPoint.FloorNumber = request.FloorNumber;
        accessPoint.PositionX = request.PositionX;
        accessPoint.PositionZ = request.PositionZ;
        accessPoint.RotationY = request.RotationY;
        accessPoint.ModelNodeName = request.ModelNodeName?.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    // DELETE: api/access-points/{id}
    [HttpDelete("{id:long}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> DeleteAccessPoint(
        long id,
        CancellationToken cancellationToken)
    {
        var accessPoint = await _dbContext.AccessPoints
            .FirstOrDefaultAsync(
                a => a.Id == id,
                cancellationToken);

        if (accessPoint == null)
        {
            return NotFound(new
            {
                message = "Access point was not found."
            });
        }

        var hasLogs = await _dbContext.AccessLogs
            .AnyAsync(
                a => a.AccessPointId == id,
                cancellationToken);

        if (hasLogs)
        {
            return Conflict(new
            {
                message = "Cannot delete access point because it has associated access logs."
            });
        }

        var hasPermissions = await _dbContext.AccessPermissions
            .AnyAsync(
                a => a.AccessPointId == id,
                cancellationToken);

        if (hasPermissions)
        {
            return Conflict(new
            {
                message = "Cannot delete access point because it has associated access permissions."
            });
        }

        _dbContext.AccessPoints.Remove(accessPoint);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return NoContent();
    }
}