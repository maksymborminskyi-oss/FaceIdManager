using FaceIdManager.Api.Data;
using FaceIdManager.Api.DTOs.AccessPermissions;
using FaceIdManager.Api.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace FaceIdManager.Api.Controllers;

[ApiController]
[Route("api/access-permissions")]
public class AccessPermissionsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public AccessPermissionsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // GET: api/access-permissions/me
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<List<AccessPermissionResponse>>> GetMyPermissions()
    {
        var userIdClaim = User.FindFirst("user_id")?.Value;

        if (!long.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var permissions = await _dbContext.AccessPermissions
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .OrderBy(p => p.AccessPoint.Name)
            .Select(p => new AccessPermissionResponse
            {
                Id = p.Id,
                UserId = p.UserId,
                UserFullName = p.User.LastName + " " + p.User.FirstName,
                AccessPointId = p.AccessPointId,
                AccessPointName = p.AccessPoint.Name,
                ValidFrom = p.ValidFrom,
                ValidUntil = p.ValidUntil,
                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt
            })
            .ToListAsync();

        return Ok(permissions);
    }

    // GET: api/access-permissions
    [Authorize(Policy = "AdminOnly")]
    [HttpGet]
    public async Task<ActionResult<List<AccessPermissionResponse>>> GetAll()
    {
        var permissions = await _dbContext.AccessPermissions
            .AsNoTracking()
            .OrderBy(p => p.User.LastName)
            .Select(p => new AccessPermissionResponse
            {
                Id = p.Id,

                UserId = p.UserId,
                UserFullName = p.User.LastName + " " +
                               p.User.FirstName,

                AccessPointId = p.AccessPointId,
                AccessPointName = p.AccessPoint.Name,

                ValidFrom = p.ValidFrom,
                ValidUntil = p.ValidUntil,

                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt
            })
            .ToListAsync();

        return Ok(permissions);
    }

    // GET: api/access-permissions/{id}
    [Authorize(Policy = "AdminOnly")]
    [HttpGet("{id:long}")]
    public async Task<ActionResult<AccessPermissionResponse>> GetById(long id)
    {
        var permission = await _dbContext.AccessPermissions
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new AccessPermissionResponse
            {
                Id = p.Id,

                UserId = p.UserId,
                UserFullName = p.User.LastName + " " +
                               p.User.FirstName,

                AccessPointId = p.AccessPointId,
                AccessPointName = p.AccessPoint.Name,

                ValidFrom = p.ValidFrom,
                ValidUntil = p.ValidUntil,

                IsActive = p.IsActive,
                CreatedAt = p.CreatedAt
            })
            .FirstOrDefaultAsync();

        if (permission == null)
        {
            return NotFound();
        }

        return Ok(permission);
    }

    // POST: api/access-permissions
    [Authorize(Policy = "AdminOnly")]
    [HttpPost]
    public async Task<ActionResult<AccessPermissionResponse>> Create(
        CreateAccessPermissionRequest request)
    {
        if (request.ValidUntil.HasValue &&
            request.ValidUntil.Value <= request.ValidFrom)
        {
            return BadRequest(new
            {
                message = "ValidUntil must be later than ValidFrom."
            });
        }

        var user = await _dbContext.AppUsers
            .FirstOrDefaultAsync(u => u.Id == request.UserId);

        if (user == null)
        {
            return NotFound(new
            {
                message = "Employee not found."
            });
        }

        if (!user.IsActive)
        {
            return BadRequest(new
            {
                message = "Cannot grant permission to an inactive employee."
            });
        }

        var accessPoint = await _dbContext.AccessPoints
            .FirstOrDefaultAsync(a => a.Id == request.AccessPointId);

        if (accessPoint == null)
        {
            return NotFound(new
            {
                message = "Access point not found."
            });
        }

        if (!accessPoint.IsActive)
        {
            return BadRequest(new
            {
                message = "Cannot grant permission to an inactive access point."
            });
        }

        var existingPermission = await _dbContext.AccessPermissions
            .FirstOrDefaultAsync(p =>
                p.UserId == request.UserId &&
                p.AccessPointId == request.AccessPointId);

        if (existingPermission != null)
        {
            if (existingPermission.IsActive)
            {
                return Conflict(new
                {
                    message = "Active permission for this employee and access point already exists."
                });
            }

            existingPermission.ValidFrom = request.ValidFrom.UtcDateTime;
            existingPermission.ValidUntil = request.ValidUntil?.UtcDateTime;
            existingPermission.IsActive = true;

            await _dbContext.SaveChangesAsync();

            return Ok(new AccessPermissionResponse
            {
                Id = existingPermission.Id,
                UserId = user.Id,
                UserFullName = user.LastName + " " + user.FirstName,
                AccessPointId = accessPoint.Id,
                AccessPointName = accessPoint.Name,
                ValidFrom = existingPermission.ValidFrom,
                ValidUntil = existingPermission.ValidUntil,
                IsActive = true,
                CreatedAt = existingPermission.CreatedAt
            });
        }

        var permission = new AccessPermission
        {
            UserId = request.UserId,
            AccessPointId = request.AccessPointId,

            ValidFrom = request.ValidFrom.UtcDateTime,
            ValidUntil = request.ValidUntil?.UtcDateTime,

            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.AccessPermissions.Add(permission);

        await _dbContext.SaveChangesAsync();

        var response = new AccessPermissionResponse
        {
            Id = permission.Id,

            UserId = user.Id,
            UserFullName = user.LastName + " " + user.FirstName,

            AccessPointId = accessPoint.Id,
            AccessPointName = accessPoint.Name,

            ValidFrom = permission.ValidFrom,
            ValidUntil = permission.ValidUntil,

            IsActive = permission.IsActive,
            CreatedAt = permission.CreatedAt
        };

        return CreatedAtAction(
            nameof(GetById),
            new { id = permission.Id },
            response);
    }

    // PUT: api/access-permissions/{id}
    [Authorize(Policy = "AdminOnly")]
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(
        long id,
        UpdateAccessPermissionRequest request)
    {
        if (request.ValidUntil.HasValue &&
            request.ValidUntil.Value <= request.ValidFrom)
        {
            return BadRequest(new
            {
                message = "ValidUntil must be later than ValidFrom."
            });
        }

        var permission = await _dbContext.AccessPermissions
            .Include(p => p.User)
            .Include(p => p.AccessPoint)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (permission == null)
        {
            return NotFound();
        }

        if (request.IsActive &&
            (!permission.User.IsActive || !permission.AccessPoint.IsActive))
        {
            return BadRequest(new
            {
                message = "Cannot activate permission for an inactive employee or access point."
            });
        }

        permission.ValidFrom = request.ValidFrom.UtcDateTime;
        permission.ValidUntil = request.ValidUntil?.UtcDateTime;
        permission.IsActive = request.IsActive;

        await _dbContext.SaveChangesAsync();

        return NoContent();
    }

    // PATCH: api/access-permissions/{id}/revoke
    [Authorize(Policy = "AdminOnly")]
    [HttpPatch("{id:long}/revoke")]
    public async Task<IActionResult> Revoke(long id)
    {
        var permission = await _dbContext.AccessPermissions
            .FirstOrDefaultAsync(p => p.Id == id);

        if (permission == null)
        {
            return NotFound();
        }

        if (!permission.IsActive)
        {
            return Conflict(new
            {
                message = "Permission is already revoked."
            });
        }

        permission.IsActive = false;

        await _dbContext.SaveChangesAsync();

        return NoContent();
    }
}