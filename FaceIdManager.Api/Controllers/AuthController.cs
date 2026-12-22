using FaceIdManager.Api.Data;
using FaceIdManager.Api.DTOs.Authentication;
using FaceIdManager.Api.Entities;
using FaceIdManager.Api.Services.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FaceIdManager.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly IPasswordHasher<Account> _passwordHasher;
    private readonly JwtTokenService _jwtTokenService;

    public AuthController(
        AppDbContext dbContext,
        IPasswordHasher<Account> passwordHasher,
        JwtTokenService jwtTokenService)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request)
    {
        var account = await _dbContext.Accounts
            .Include(a => a.Role)
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.Username == request.Username);

        if (account is null)
        {
            return Unauthorized(new
            {
                message = "Неверное имя пользователя или пароль."
            });
        }

        if (!account.IsActive || !account.User.IsActive)
        {
            return Unauthorized(new
            {
                message = "Учётная запись неактивна."
            });
        }

        var passwordResult = _passwordHasher.VerifyHashedPassword(
            account,
            account.PasswordHash,
            request.Password);

        if (passwordResult == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new
            {
                message = "Неверное имя пользователя или пароль."
            });
        }

        var response = _jwtTokenService.CreateToken(account);

        return Ok(response);
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<RegisterResponse>> Register(
        [FromBody] RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var username = request.Username.Trim();

        // Проверяем уникальность Email.
        if (await _dbContext.AppUsers.AnyAsync(u => u.Email.ToLower() == email))
        {
            return Conflict(new
            {
                message = "Пользователь с таким Email уже существует."
            });
        }

        // Проверяем уникальность имени пользователя.
        if (await _dbContext.Accounts.AnyAsync(a =>
            a.Username.ToLower() == username.ToLower()))
        {
            return Conflict(new
            {
                message = "Это имя пользователя уже занято."
            });
        }

        // Получаем стандартную роль Employee.
        var employeeRole = await _dbContext.Roles
            .FirstOrDefaultAsync(r => r.Name == "Employee");

        if (employeeRole is null)
            return StatusCode(500, new { message = "Роль Employee не найдена." });

        // Получаем отдел и должность Unassigned.
        var department = await _dbContext.Departments
            .FirstOrDefaultAsync(d => d.Name == "Unassigned");

        var position = await _dbContext.Positions
            .FirstOrDefaultAsync(p => p.Name == "Unassigned");

        if (department is null || position is null)
        {
            return StatusCode(500, new
            {
                message = "Не найдены стандартные отдел или должность."
            });
        }

        // Создаём сотрудника.
        var user = new AppUser
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            MiddleName = request.MiddleName?.Trim(),
            Email = email,
            DepartmentId = department.Id,
            PositionId = position.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.AppUsers.Add(user);

        // Создаём аккаунт.
        var account = new Account
        {
            User = user,
            RoleId = employeeRole.Id,
            Username = username,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        account.PasswordHash = _passwordHasher.HashPassword(
            account, request.Password);

        _dbContext.Accounts.Add(account);

        // Создаём уведомления для активных администраторов.
        var adminAccounts = await _dbContext.Accounts
            .Include(a => a.Role)
            .Where(a => a.IsActive && a.Role.Name == "Admin")
            .ToListAsync();

        foreach (var admin in adminAccounts)
        {
            _dbContext.Notifications.Add(new Notification
            {
                AccountId = admin.Id,
                RelatedUser = user,
                Type = "NewUserRegistration",
                Title = "Новый пользователь",
                Message = $"Пользователь {user.LastName} {user.FirstName} зарегистрировался. Необходимо назначить отдел и должность.",
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            });
        }

        await _dbContext.SaveChangesAsync();

        return Ok(new RegisterResponse
        {
            UserId = user.Id,
            AccountId = account.Id,
            Username = account.Username,
            Message = "Регистрация успешно завершена."
        });
    }
}