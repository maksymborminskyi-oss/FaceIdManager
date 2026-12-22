using Microsoft.AspNetCore.Authorization;
using FaceIdManager.Api.Data;
using FaceIdManager.Api.DTOs.AccessControl;
using FaceIdManager.Api.Services.AccessControl;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FaceIdManager.Api.Controllers;

[ApiController]
[Route("api/access-controller")]
public class AccessControllerController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IAccessController _accessController;

    public AccessControllerController(
        AppDbContext dbContext,
        IAccessController accessController)
    {
        _dbContext = dbContext;
        _accessController = accessController;
    }

    // GET: api/access-controller/{accessPointId}/state
    [HttpGet("{accessPointId:long}/state")]
    [Authorize(Policy = "AdminOrOperator")]
    public async Task<IActionResult> GetDoorState(
        long accessPointId,
        CancellationToken cancellationToken)
    {
        var accessPoint = await _dbContext.AccessPoints
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == accessPointId,
                cancellationToken);

        if (accessPoint is null)
        {
            return NotFound(new
            {
                message = "Access point does not exist."
            });
        }

        var state = _accessController.GetDoorState(accessPointId);

        return Ok(new
        {
            accessPointId = accessPoint.Id,
            accessPointName = accessPoint.Name,
            doorState = state.ToString()
        });
    }

    // GET: api/access-controller/states
    [HttpGet("states")]
    [Authorize(Policy = "AdminOrOperator")]
    public async Task<ActionResult<List<DoorStatusResponse>>> GetAllDoorStates(
        CancellationToken cancellationToken)
    {
        var doors = await _dbContext.AccessPoints
            .AsNoTracking()
            .Select(accessPoint => new DoorStatusResponse
            {
                AccessPointId = accessPoint.Id,
                Name = accessPoint.Name,
                Location = accessPoint.Location,
                IsActive = accessPoint.IsActive,
                FloorNumber = accessPoint.FloorNumber,
                PositionX = accessPoint.PositionX,
                PositionZ = accessPoint.PositionZ,
                RotationY = accessPoint.RotationY
            })
            .OrderBy(accessPoint => accessPoint.FloorNumber)
            .ThenBy(accessPoint => accessPoint.Name)
            .ToListAsync(cancellationToken);

        foreach (var door in doors)
        {
            door.DoorState = _accessController
                .GetDoorState(door.AccessPointId)
                .ToString();
        }

        return Ok(doors);
    }
}
