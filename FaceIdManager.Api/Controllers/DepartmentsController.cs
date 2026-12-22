using Microsoft.AspNetCore.Authorization;
using FaceIdManager.Api.Data;
using FaceIdManager.Api.DTOs.Departments;
using FaceIdManager.Api.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FaceIdManager.Api.Controllers;

[ApiController]
[Route("api/departments")]
public class DepartmentsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public DepartmentsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    private static DepartmentResponse ToResponse(Department department)
    {
        return new DepartmentResponse
        {
            Id = department.Id,
            Name = department.Name,
            Description = department.Description,
            CreatedAt = department.CreatedAt
        };
    }

    [HttpGet]
    [Authorize(Policy = "AdminOrOperator")]
    public async Task<IActionResult> GetAll()
    {
        var departments = await _dbContext.Departments
            .AsNoTracking()
            .ToListAsync();

        var response = departments
            .Select(ToResponse)
            .ToList();
        
        return Ok(response);
    }

    [HttpGet("{id:long}")]
    [Authorize(Policy = "AdminOrOperator")]
    public async Task<IActionResult> GetDepartmentById(long id)
    {
        var department = await _dbContext.Departments
            .FindAsync(id);

        if (department == null)
        {
            return NotFound();
        }

        return Ok(ToResponse(department));
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> CreateDepartment(
        CreateDepartmentRequest createDepartment
    )
    {
        var nameExists = await _dbContext.Departments
            .AnyAsync(d => d.Name == createDepartment.Name);

        if (nameExists)
        {
            return Conflict(new
            {
                message = "A department with this name already exists."
            });
        }

        var department = new Department
        {
            Name = createDepartment.Name,
            Description = createDepartment.Description
        };

        await _dbContext.Departments.AddAsync(department);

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
                message = "A department wiht this name already exists."
            });
        }

        var response = ToResponse(department);

        return CreatedAtAction(
            nameof(GetDepartmentById),
            new { id = department.Id },
            response
        );
    }
 
    [HttpPut("{id:long}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> UpdateDepartment(
        long id,
        UpdateDepartmentRequest request
    )
    {
        var department = await _dbContext.Departments
            .FindAsync(id);

        if (department == null)
        {
            return NotFound();
        }

        var nameExists = await _dbContext.Departments
            .AnyAsync(d => d.Name == request.Name && d.Id != id);

        if (nameExists)
        {
            return Conflict(new
            {
                message = "A department with this name already exists."
            });
        }

        department.Name = request.Name;
        department.Description = request.Description;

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
                message = "A department with this name already exists."
            });
        }

        return NoContent();
    }

    [HttpDelete("{id:long}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> DeleteDepartment(
        long id
    )
    {
        var department = await _dbContext.Departments
            .FindAsync(id);

        if (department == null)
        {
            return NotFound();
        }

        var usersCount = await _dbContext.AppUsers
            .CountAsync(u => u.DepartmentId == id);

        if (usersCount > 0)
        {
            return Conflict(new
            {
                code = "DEPARTMENT_HAS_USERS",
                message = "Cannot delete department because it has assigned employees.",
                usersCount
            });
        }

        try
        {
            _dbContext.Departments.Remove(department);
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException postgresException
                && postgresException.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return Conflict(new
            {
                code = "DEPARTMENT_HAS_DEPANDENCIES",
                message = "Cannot delete department because relates records exist."
            });
        }

        return NoContent();
    }

    // PUT: api/departments/{id}/transefer-users
    // Transfer of all employees to a new branch.
    [HttpPut("{id:long}/transfer-users")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> TransferUsers(
        long id,
        TransferUsersRequest request
    )
    {
        var sourceDepartmentExist = await _dbContext.Departments
            .AnyAsync(d => d.Id == id); 

        if (!sourceDepartmentExist)
        {
            return NotFound(new
            {
                message = $"Source department with ID {id} not found."
            });
        }

        var targetDepartmentExist = await _dbContext.Departments
            .AnyAsync(d => d.Id == request.TargetDepartmentId);

        if (!targetDepartmentExist)
        {
            return NotFound(new
            {
                message = $"Target department with ID {request.TargetDepartmentId} not found."
            });
        }

        if (id == request.TargetDepartmentId)
        {
            return BadRequest(new
            {
                message = "Source and target departments cannot be the same."
            });
        }

        var transferredUsersCount = await _dbContext.AppUsers
            .Where(u => u.DepartmentId == id)
            .ExecuteUpdateAsync(setters => 
                setters.SetProperty(
                    u => u.DepartmentId,
                    request.TargetDepartmentId
                )
            );
      
        return Ok(new
        {
            sourceDepartmentId = id,
            targetDepartmentId = request.TargetDepartmentId,
            transferredUsersCount = transferredUsersCount
        });
    }

    // PUT: /api/departments/{id}/transfer-and-delete
    [HttpPut("{id:long}/transfer-and-delete")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> TransferAndDelete(
        long id,
        TransferUsersRequest request
    )
    {
        int transferredUsersCount = 0;
        
        var sourceDepartmentExist = await _dbContext.Departments
            .AnyAsync(d => d.Id == id); 

        if (!sourceDepartmentExist)
        {
            return NotFound(new
            {
                message = $"Source department with ID {id} not found."
            });
        }

        var targetDepartmentExist = await _dbContext.Departments
            .AnyAsync(d => d.Id == request.TargetDepartmentId);

        if (!targetDepartmentExist)
        {
            return NotFound(new
            {
                message = $"Target department with ID {request.TargetDepartmentId} not found."
            });
        }

        if (id == request.TargetDepartmentId)
        {
            return BadRequest(new
            {
                message = "Source and target departments cannot be the same."
            });
        }
        
        await using var transaction = 
            await _dbContext.Database.BeginTransactionAsync();

        try
        {
            transferredUsersCount = await _dbContext.AppUsers
                .Where(u => u.DepartmentId == id)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        u => u.DepartmentId,
                        request.TargetDepartmentId
                    )
                );

            var sourceDepartment = await _dbContext.Departments
                .FirstAsync(d => d.Id == id);

            _dbContext.Departments.Remove(sourceDepartment);

            await _dbContext.SaveChangesAsync();

            await transaction.CommitAsync();
        }
        catch 
        {
            await transaction.RollbackAsync();
            throw;
        }

        return Ok(new
        {
            message = "Department successfully deleted.",
            sourceDepartmentId = id,
            targetDepartmentId = request.TargetDepartmentId,
            transferredUsersCount
        });
    }
}