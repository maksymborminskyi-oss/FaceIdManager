using Microsoft.AspNetCore.Authorization;
using FaceIdManager.Api.Data;
using FaceIdManager.Api.DTOs.Buildings;
using FaceIdManager.Api.Entities.Buildings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FaceIdManager.Api.Controllers;

[ApiController]
[Route("api/buildings")]
public class BuildingsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public BuildingsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> CreateBuilding(
        CreateBuildingRequest request,
        CancellationToken cancellationToken)
    {
        var codeExists = await _dbContext.Buildings
            .AnyAsync(building => building.Code == request.Code, cancellationToken);

        if (codeExists)
        {
            return Conflict(new
            {
                message = "A building with this code already exists."
            });
        }

        var building = new Building
        {
            Code = request.Code,
            Name = request.Name,
            Location = request.Location,
            IsActive = request.IsActive
        };

        _dbContext.Buildings.Add(building);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(
            nameof(GetBuilding),
            new { id = building.Id },
            new
            {
                building.Id,
                building.Code,
                building.Name,
                building.Location,
                building.IsActive
            });
    }

    [HttpPut("{id:long}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> UpdateBuilding(
        long id,
        UpdateBuildingRequest request,
        CancellationToken cancellationToken)
    {
        var building = await _dbContext.Buildings
            .FirstOrDefaultAsync(
                building => building.Id == id,
                cancellationToken);

        if (building == null)
        {
            return NotFound(new
            {
                message = "Building was not found."
            });
        }

        building.Name = request.Name;
        building.Location = request.Location;
        building.IsActive = request.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    [HttpPost("{id:long}/detach-access-points")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> DetachAccessPoints(
        long id,
        CancellationToken cancellationToken)
    {
        var buildingExists = await _dbContext.Buildings
            .AnyAsync(
                building => building.Id == id,
                cancellationToken);

        if (!buildingExists)
        {
            return NotFound(new
            {
                message = "Building was not found."
            });
        }

        var detachedCount = await _dbContext.AccessPoints
            .Where(point => point.BuildingId == id)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(point => point.BuildingId, (long?)null)
                    .SetProperty(point => point.ModelNodeName, (string?)null),
                cancellationToken);

        return Ok(new
        {
            message = "Access points were detached from the building.",
            detachedCount
        });
    }

    [HttpDelete("{id:long}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> DeleteBuilding(
        long id,
        CancellationToken cancellationToken)
    {
        var building = await _dbContext.Buildings
            .FirstOrDefaultAsync(
                building => building.Id == id,
                cancellationToken);

        if (building == null)
        {
            return NotFound(new
            {
                message = "Building was not found."
            });
        }

        var hasModels = await _dbContext.BuildingModels
            .AnyAsync(model => model.BuildingId == id, cancellationToken);

        var hasAccessPoints = await _dbContext.AccessPoints
            .AnyAsync(point => point.BuildingId == id, cancellationToken);

        if (hasModels || hasAccessPoints)
        {
            return Conflict(new
            {
                message = "Building cannot be deleted because it has associated models or access points."
            });
        }

        _dbContext.Buildings.Remove(building);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    [HttpGet]
    [Authorize(Policy = "AdminOrOperator")]
    public async Task<ActionResult<List<BuildingResponse>>> GetBuildings(
        CancellationToken cancellationToken)
    {
        var buildings = await _dbContext.Buildings
            .AsNoTracking()
            .Select(building => new BuildingResponse
            {
                Id = building.Id,
                Code = building.Code,
                Name = building.Name,
                Location = building.Location,
                IsActive = building.IsActive,
                AccessPointsCount = building.AccessPoints.Count,
                HasActiveModel = building.Models.Any(model => model.IsActive),
                ModelUploadedAt = building.Models
                    .Where(model => model.IsActive)
                    .Select(model => (DateTime?)model.UploadedAt)
                    .FirstOrDefault()
            })
            .OrderBy(building => building.Name)
            .ToListAsync(cancellationToken);

        return Ok(buildings);
    }

    [HttpGet("{id:long}")]
    [Authorize(Policy = "AdminOrOperator")]
    public async Task<ActionResult<BuildingDetailsResponse>> GetBuilding(
        long id,
        CancellationToken cancellationToken)
    {
        var building = await _dbContext.Buildings
            .AsNoTracking()
            .Where(building => building.Id == id)
            .Select(building => new BuildingDetailsResponse
            {
                Id = building.Id,
                Code = building.Code,
                Name = building.Name,
                Location = building.Location,
                IsActive = building.IsActive,

                ActiveModel = building.Models
                    .Where(model => model.IsActive)
                    .Select(model => new BuildingModelInfo
                    {
                        Id = model.Id,
                        FileName = model.FileName,
                        FileHash = model.FileHash,
                        UploadedAt = model.UploadedAt
                    })
                    .FirstOrDefault(),

                AccessPoints = building.AccessPoints
                    .OrderBy(point => point.FloorNumber)
                    .ThenBy(point => point.Name)
                    .Select(point => new BuildingAccessPointInfo
                    {
                        Id = point.Id,
                        Code = point.Code,
                        Name = point.Name,
                        Location = point.Location,
                        IsActive = point.IsActive,
                        FloorNumber = point.FloorNumber,
                        PositionX = point.PositionX,
                        PositionZ = point.PositionZ,
                        RotationY = point.RotationY,
                        ModelNodeName = point.ModelNodeName
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (building == null)
        {
            return NotFound(new
            {
                message = "Building was not found."
            });
        }

        return Ok(building);
    }
}
