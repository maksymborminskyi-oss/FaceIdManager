using Microsoft.AspNetCore.Authorization;
using FaceIdManager.Api.Data;
using FaceIdManager.Api.DTOs.Roles;
using FaceIdManager.Api.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FaceIdManager.Api.Controllers;

[ApiController]
[Route("api/roles")]
public class RolesController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public RolesController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<List<RoleResponse>>> GetRoles()
    {
        var roles = await _dbContext.Roles
            .AsNoTracking()
            .Select(role => new RoleResponse
            {
                Id = role.Id,
                Name = role.Name,
                Description = role.Description,
                CreatedAt = role.CreatedAt
            })
            .ToListAsync();

        return Ok(roles);
    }

    [HttpGet("{id:long}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<RoleResponse>> GetRoleById(long id)
    {
        var role = await _dbContext.Roles
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RoleResponse
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description,
                CreatedAt = r.CreatedAt
            })
            .FirstOrDefaultAsync();

        if (role is null)
        {
            return NotFound();
        }
        
        return Ok(role);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<RoleResponse>> CreateRole(
        CreateRoleRequest request
    )
    {
        var nameExists = await _dbContext.Roles
            .AnyAsync(role => role.Name == request.Name);

        if (nameExists)
        {
            return Conflict(new
            {
                message = "A role with this name already exists."
            });
        }

        var role = new Role
        {
            Name = request.Name,
            Description = request.Description
        };

        _dbContext.Roles.Add(role);

        try
        {
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is Npgsql.PostgresException postrgesException
                && postrgesException.SqlState == Npgsql.PostgresErrorCodes.UniqueViolation)
        {
            return Conflict(new
            {
                message = "A role with this name already exists."
            });
        }

        var response = new RoleResponse
        {
            Id = role.Id,
            Name = role.Name,
            Description = role.Description,
            CreatedAt = role.CreatedAt
        };

        return CreatedAtAction(
            nameof(GetRoleById),
            new { id = role.Id },
            response);
    }

    [HttpPut("{id:long}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> UpdateRole(
        long id,
        UpdateRoleRequest request
    )
    {
        var role = await _dbContext.Roles
            .FirstOrDefaultAsync(role => role.Id == id);

        if (role is null)
        {
            return NotFound();
        }

        var nameExists = await _dbContext.Roles
            .AnyAsync(role => 
                role.Name == request.Name &&
                role.Id != id);

        if (nameExists)
        {
            return Conflict(new
            {
                message = "a role with this name alreeady exists."
            });
        }

        role.Name = request.Name;
        role.Description = request.Description;

        try
        {
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is Npgsql.PostgresException postgresException
                && postgresException.SqlState == Npgsql.PostgresErrorCodes.UniqueViolation)
        {
            return Conflict(new
            {
                message = "A role with this name already exists."
            });
        }

        return NoContent();
    }

    [HttpDelete("{id:long}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> DeleteRole(long id)
    {
        var role = await _dbContext.Roles
            .FirstOrDefaultAsync(role => role.Id == id);

        if (role is null)
        {
            return NotFound();
        }

        var hasAccounts = await _dbContext.Accounts
            .AnyAsync(account => account.RoleId == id);

        if (hasAccounts)
        {
            return Conflict(new
            {
                message = "Cannot delete this role deleuse it is assigned to one more accounts."
            });
        }

        _dbContext.Roles.Remove(role);

        await _dbContext.SaveChangesAsync();

        return NoContent();
    }
}