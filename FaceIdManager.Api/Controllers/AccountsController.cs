using FaceIdManager.Api.Data;
using FaceIdManager.Api.DTOs.Accounts;
using FaceIdManager.Api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace FaceIdManager.Api.Controllers;

[ApiController]
[Route("api/accounts")]
public class AccountsController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IPasswordHasher<Account> _passwordHasher;

    public AccountsController(
        AppDbContext dbContext,
        IPasswordHasher<Account> passwordHasher)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<AccountResponse>> GetMyAccount()
    {
        var accountIdClaim = User.FindFirst("account_id")?.Value;

        if (!long.TryParse(accountIdClaim, out var accountId))
        {
            return Unauthorized();
        }

        var account = await _dbContext.Accounts
            .AsNoTracking()
            .Include(a => a.Role)
            .FirstOrDefaultAsync(a => a.Id == accountId);

        if (account == null)
        {
            return NotFound();
        }

        var response = new AccountResponse
        {
            Id = account.Id,
            UserId = account.UserId,
            Username = account.Username,
            RoleId = account.RoleId,
            RoleName = account.Role.Name,
            IsActive = account.IsActive,
            CreatedAt = account.CreatedAt
        };

        return Ok(response);
    }

    [HttpPut("me/password")]
    [Authorize]
    public async Task<IActionResult> ChangeMyPassword(
        ChangeMyPasswordRequest request)
    {
        var accountIdClaim = User.FindFirst("account_id")?.Value;

        if (!long.TryParse(accountIdClaim, out var accountId))
        {
            return Unauthorized();
        }

        var account = await _dbContext.Accounts.FindAsync(accountId);

        if (account == null)
        {
            return NotFound();
        }

        var passwordResult = _passwordHasher.VerifyHashedPassword(
            account,
            account.PasswordHash,
            request.CurrentPassword
        );

        if (passwordResult == PasswordVerificationResult.Failed)
        {
            return BadRequest(new
            {
                message = "Current password is incorrect."
            });
        }

        if (string.IsNullOrWhiteSpace(request.NewPassword) ||
            request.NewPassword.Length < 8)
        {
            return BadRequest(new
            {
                message = "New password must contain at least 8 characters."
            });
        }

        account.PasswordHash = _passwordHasher.HashPassword(
            account,
            request.NewPassword
        );

        await _dbContext.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<List<AccountResponse>>> GetAccounts()
    {
        var accounts = await _dbContext.Accounts
            .AsNoTracking()
            .Include(a => a.Role)
            .ToListAsync();

        var response = accounts.Select(a => new AccountResponse
        {
            Id = a.Id,
            UserId = a.UserId,
            Username = a.Username,
            RoleId = a.RoleId,
            RoleName = a.Role.Name,
            IsActive = a.IsActive,
            CreatedAt = a.CreatedAt
        }).ToList();

        return Ok(response);
    }

    [HttpGet("{id:long}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<AccountResponse>> GetAccountById(long id)
    {
        var account = await _dbContext.Accounts
            .AsNoTracking()
            .Include(a => a.Role)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (account == null)
        {
            return NotFound();
        }

        var response = new AccountResponse
        {
            Id = account.Id,
            UserId = account.UserId,
            Username = account.Username,
            RoleId = account.RoleId,
            RoleName = account.Role.Name,
            IsActive = account.IsActive,
            CreatedAt = account.CreatedAt
        };

        return Ok(response);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<AccountResponse>> CreateAccount(
        CreateAccountRequest request)
    {
        var userExists = await _dbContext.AppUsers
            .AnyAsync(u => u.Id == request.UserId);

        if (!userExists)
        {
            return BadRequest(new
            {
                message = $"User with ID {request.UserId} does not exist."
            });
        }

        var accountExists = await _dbContext.Accounts
            .AnyAsync(a => a.UserId == request.UserId);

        if (accountExists)
        {
            return Conflict(new
            {
                message = $"An account for user ID {request.UserId} already exists."
            });
        }

        var role = await _dbContext.Roles
            .FirstOrDefaultAsync(r => r.Id == request.RoleId);

        if (role == null)
        {
            return BadRequest(new
            {
                message = $"Role with ID {request.RoleId} does not exist."
            });
        }

        var usernameExists = await _dbContext.Accounts
            .AnyAsync(a => a.Username == request.Username);

        if (usernameExists)
        {
            return Conflict(new
            {
                message = $"Username '{request.Username}' is already taken."
            });
        }

        var account = new Account
        {
            UserId = request.UserId,
            RoleId = request.RoleId,
            Username = request.Username,
            CreatedAt = DateTime.UtcNow
        };

        account.PasswordHash = _passwordHasher.HashPassword(account, request.Password);

        _dbContext.Accounts.Add(account);
        await _dbContext.SaveChangesAsync();

        var response = new AccountResponse
        {
            Id = account.Id,
            UserId = account.UserId,
            Username = account.Username,
            RoleId = account.RoleId,
            RoleName = role.Name,
            IsActive = account.IsActive,
            CreatedAt = account.CreatedAt
        };

        return CreatedAtAction(nameof(GetAccountById), new { id = account.Id }, response);
    }

    [HttpPut("{id:long}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> UpdateAccount(
        long id,
        UpdateAccountRequest request)
    {
        var account = await _dbContext.Accounts
            .FindAsync(id);

        if (account == null)
        {
            return NotFound();
        }

        var roleExists = await _dbContext.Roles
            .AnyAsync(r => r.Id == request.RoleId);

        if (!roleExists)
        {
            return BadRequest(new
            {
                message = $"Role with ID {request.RoleId} does not exist."
            });
        }

        var usernameExists = await _dbContext.Accounts
            .AnyAsync(a => a.Username == request.Username && a.Id != id);
        
        if (usernameExists)
        {
            return Conflict(new
            {
                message = $"Username '{request.Username}' is already taken."
            });
        }

        account.RoleId = request.RoleId;
        account.Username = request.Username;
        account.IsActive = request.IsActive;

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            account.PasswordHash = _passwordHasher.HashPassword(account, request.Password);
        }

        await _dbContext.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id:long}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> DeleteAccount(long id)
    {
        var account = await _dbContext.Accounts
            .FindAsync(id);

        if (account == null)
        {
            return NotFound();
        }

        _dbContext.Accounts.Remove(account);
        await _dbContext.SaveChangesAsync();

        return NoContent();
    }
}