using FaceIdManager.Api.Data;
using FaceIdManager.Api.DTOs.AppUsers;
using FaceIdManager.Api.DTOs.Common;
using FaceIdManager.Api.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Npgsql;

namespace FaceIdManager.Api.Controllers;

[ApiController]
[Route("api/users")]
public class AppUsersController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<AppUsersController> _logger;

    public AppUsersController(
        AppDbContext dbContext,
        IWebHostEnvironment environment,
        ILogger<AppUsersController> logger)
    {
        _dbContext = dbContext;
        _environment = environment;
        _logger = logger;
    }

    private static AppUserResponse ToResponse(AppUser appUser)
    {
        return new AppUserResponse
        {
            Id = appUser.Id,
            FirstName = appUser.FirstName,
            LastName = appUser.LastName,
            MiddleName = appUser.MiddleName,
            Email = appUser.Email,
            DepartmentId = appUser.DepartmentId,
            DepartmentName = appUser.Department.Name,
            PositionId = appUser.PositionId,
            PositionName = appUser.Position.Name,
            IsActive = appUser.IsActive,
            CreatedAt = appUser.CreatedAt
        };
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<AppUserResponse>> GetCurrentUser()
    {
        var userIdClaim = User.FindFirst("user_id")?.Value;

        if (!long.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized();
        }

        var appUser = await _dbContext.AppUsers
            .AsNoTracking()
            .Include(user => user.Department)
            .Include(user => user.Position)
            .FirstOrDefaultAsync(user => user.Id == userId);

        if (appUser is null)
        {
            return NotFound();
        }

        return Ok(ToResponse(appUser));
    }

    [Authorize(Policy = "AdminOrOperator")]
    [HttpGet("statistics")]
    public async Task<ActionResult<EmployeeStatisticsResponse>> GetStatistics()
    {
        var totalUsers = await _dbContext.AppUsers.CountAsync();

        var activeUsers = await _dbContext.AppUsers
            .CountAsync(user => user.IsActive);

        var response = new EmployeeStatisticsResponse
        {
            TotalUsers = totalUsers,
            ActiveUsers = activeUsers,
            InactiveUsers = totalUsers - activeUsers
        };

        return Ok(response);
    }

    // GET: .../users
    [Authorize(Policy = "AdminOrOperator")]
    [HttpGet]
    public async Task<IActionResult> GetUsers(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        [FromQuery] long? departmentId,
        [FromQuery] long? positionId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        // Validate pagination parameters.
        if (page < 1)
        {
            return BadRequest(new
            {
                message = "Page must be greater than or equal to 1."
            });
        }

        if (pageSize < 1 || pageSize > 100)
        {
            return BadRequest(new
            {
                message = "Page size must be between 1 and 100."
            });
        }

        // Base query.
        var query = _dbContext.AppUsers
            .AsNoTracking()
            .AsQueryable();

        // Search by employee information.
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";

            query = query.Where(user =>
                EF.Functions.ILike(user.FirstName, pattern) ||
                EF.Functions.ILike(user.LastName, pattern) ||
                (user.MiddleName != null &&
                EF.Functions.ILike(user.MiddleName, pattern)) ||
                EF.Functions.ILike(user.Email, pattern) ||
                EF.Functions.ILike(user.Department.Name, pattern) ||
                EF.Functions.ILike(user.Position.Name, pattern)
            );
        }

        // Filter by activity status.
        if (isActive.HasValue)
        {
            query = query.Where(user =>
                user.IsActive == isActive.Value);
        }

        // Filter by department.
        if (departmentId.HasValue)
        {
            query = query.Where(user =>
                user.DepartmentId == departmentId.Value);
        }

        // Filter by position.
        if (positionId.HasValue)
        {
            query = query.Where(user =>
                user.PositionId == positionId.Value);
        }

        // Count matching records before pagination.
        var totalCount = await query.CountAsync();

        // Calculate pagination.
        var skip = (int)Math.Min(
            (long)(page - 1) * pageSize,
            int.MaxValue);

        // Retrieve only the required page.
        var users = await query
            .OrderBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .Select(user => new AppUserResponse
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                MiddleName = user.MiddleName,
                Email = user.Email,
                DepartmentId = user.DepartmentId,
                DepartmentName = user.Department.Name,
                PositionId = user.PositionId,
                PositionName = user.Position.Name,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt
            })
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync();

        // Build paginated response.
        var response = new PagedResponse<AppUserResponse>
        {
            Items = users,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };

        return Ok(response);
    }

    [Authorize(Policy = "AdminOrOperator")]
    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetUserById(long id)
    {
        var user = await _dbContext.AppUsers
            .AsNoTracking()
            .Include(user => user.Department)
            .Include(user => user.Position)
            .FirstOrDefaultAsync(user => user.Id == id);

        if (user == null)
        {
            return NotFound();
        } 

        return Ok(ToResponse(user));
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpPost]
    public async Task<IActionResult> CreateUser(
        CreateAppUserRequest request
    )
    {
        var emailExists = await _dbContext.AppUsers
            .AnyAsync(u => u.Email == request.Email);

        if (emailExists)
        {
            return Conflict(new
            {
                message = "A user with this email already exists."
            });
        }

        var departmentExists = await _dbContext.Departments
            .AnyAsync(d => d.Id == request.DepartmentId);

        if (!departmentExists)
        {
            return BadRequest(new
            {
                message = "Department does not exist."
            });
        }

        var positionExists = await _dbContext.Positions
            .AnyAsync(p => p.Id == request.PositionId);

        if (!positionExists)
        {
            return BadRequest(new
            {
                message = "Position does not exist."
            });
        }

        var user = new AppUser
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            MiddleName = request.MiddleName,
            Email = request.Email,
            DepartmentId = request.DepartmentId,
            PositionId = request.PositionId
        };

        _dbContext.AppUsers.Add(user);

        try
        {
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException pgEx &&
                pgEx.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Conflict(new
            {
                message = "A user with this email already exists."
            });
        }

        var response = await _dbContext.AppUsers
            .AsNoTracking()
            .Where(u => u.Id == user.Id)
            .Select(u => new AppUserResponse
            {
                Id = u.Id,
                FirstName = u.FirstName,
                LastName = u.LastName,
                MiddleName = u.MiddleName,
                Email = u.Email,
                DepartmentId = u.DepartmentId,
                DepartmentName = u.Department.Name,
                PositionId = u.PositionId,
                PositionName = u.Position.Name,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt
            })
            .FirstOrDefaultAsync();

        return CreatedAtAction(
            nameof(GetUserById),
            new { id = user.Id },
            response
        );
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpPut("{id:long}")]
    public async Task<IActionResult> UpdateUser(
        long id,
        UpdateAppUserRequest request
    )
    {
        var user = await _dbContext.AppUsers
            .FindAsync(id);

        if (user == null)
        {
            return NotFound();
        }

        var emailExists = await _dbContext.AppUsers
            .AnyAsync(u => u.Email == request.Email && u.Id != id);

        if (emailExists)
        {
            return Conflict(new
            {
                message = "A user with this email already exists."
            });
        }

        var departmentExist = await _dbContext.Departments
            .AnyAsync(d => d.Id == request.DepartmentId);

        if (!departmentExist)
        {
            return BadRequest(new
            {
                message = "Department does not exist."
            });
        }

        var positionExist = await _dbContext.Positions
            .AnyAsync(p => p.Id == request.PositionId);

        if (!positionExist)
        {
            return BadRequest(new
            {
                message = "Position does not exist."
            });
        }

        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.MiddleName = request.MiddleName;
        user.Email = request.Email;
        user.DepartmentId = request.DepartmentId;
        user.PositionId = request.PositionId;
        user.IsActive = request.IsActive;

        try
        {
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException postgresException
                && postgresException.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return Conflict(new
            {
                message = "A user with this email already exists."
            });
        }

        return NoContent();
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpDelete("{id:long}")]
    public async Task<ActionResult> DeleteUser(long id)
    {
        var user = await _dbContext.AppUsers
            .Include(u => u.Account)
            .Include(u => u.AccessPermissions)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
        {
            return NotFound(new
            {
                message = "Сотрудник не найден."
            });
        }

        user.IsActive = false;

        if (user.Account != null)
        {
            user.Account.IsActive = false;
        }

        foreach (var permission in user.AccessPermissions)
        {
            permission.IsActive = false;
        }

        await _dbContext.SaveChangesAsync();

        return NoContent();
    }
}