using Microsoft.AspNetCore.Authorization;
using FaceIdManager.Api.Data;
using FaceIdManager.Api.DTOs.Positions;
using FaceIdManager.Api.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FaceIdManager.Api.Controllers;

[ApiController]
[Route("api/positions")]
public class PositionsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public PositionsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [Authorize(Policy = "AdminOrOperator")]
    public async Task<ActionResult<List<PositionResponse>>> GetPositions()
    {
        var position = await _dbContext.Positions
            .AsNoTracking()
            .Select(position => new PositionResponse
            {
                Id = position.Id,
                Name = position.Name,
                Desctiption = position.Description,
                CreatedAt = position.CreatedAt
            })
            .ToListAsync();

        return Ok(position);
    }

    [HttpGet("{id:long}")]
    [Authorize(Policy = "AdminOrOperator")]
    public async Task<ActionResult<PositionResponse>> GetPositionById(long id)
    {
        var position = await _dbContext.Positions
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new PositionResponse
            {
                Id = p.Id,
                Name = p.Name,
                Desctiption = p.Description,
                CreatedAt = p.CreatedAt
            })
            .FirstOrDefaultAsync();
        
        if (position is null)
        {
            return NotFound();
        }

        return Ok(position);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<PositionResponse>> CreatePosition(
        CreatePositionRequest request
    )
    {
        var nameExists = await _dbContext.Positions
            .AnyAsync(p => p.Name == request.Name);

        if (nameExists)
        {
            return Conflict(new
            {
                message = "A position with this name already exists."
            });
        }

        var position = new Position
        {
            Name = request.Name,
            Description = request.Description
        };

        _dbContext.Positions.Add(position);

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
                message = "A position with this name already exists."
            });
        }

        var response = new PositionResponse
        {
            Id = position.Id,
            Name = position.Name,
            Desctiption = position.Description,
            CreatedAt = position.CreatedAt
        };

        return CreatedAtAction(
            nameof(GetPositionById),
            new { id = position.Id },
            response
        );
    }

    [HttpPut("{id:long}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<PositionResponse>> UpdatePosition(
        long id,
        UpdatePositionRequest request
    )
    {
        var position = await _dbContext.Positions
            .FirstOrDefaultAsync(p => p.Id == id);

        if (position is null)
        {
            return NotFound();
        }

        var nameExists = await _dbContext.Positions
            .AnyAsync(p => p.Name == request.Name 
                && position.Id != id);

        if (nameExists)
        {
            return Conflict(new
            {
                message = "A position with this name already exists."
            });
        }

        position.Name = request.Name;
        position.Description = request.Descripotion;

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
                message = "A position with this name already exists."
            });
        }

        return NoContent();
    }

    [HttpDelete("{id:long}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> DeletePosition(long id)
    {
        var position = await _dbContext.Positions
            .FirstOrDefaultAsync(p => p.Id == id);

        if (position is null)
        {
            return NotFound();
        }

        var hasUsers = await _dbContext.AppUsers
            .AnyAsync(user => user.PositionId == id);

        if (hasUsers)
        {
            return Conflict(new
            {
                message = "Cannot delete this position decause it is assigned to one more users."
            });
        }

        _dbContext.Positions.Remove(position);
        
        await _dbContext.SaveChangesAsync();

        return NoContent();
    }
}