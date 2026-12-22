using FaceIdManager.Api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FaceIdManager.Api.Data;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        AppDbContext db,
        IConfiguration configuration,
        IPasswordHasher<Account> passwordHasher,
        CancellationToken cancellationToken = default)
    {
        // Создаём стандартные роли.
        var requiredRoles = new Dictionary<string, string>
        {
            ["Employee"] = "Standard employee",
            ["Operator"] = "System operator",
            ["Admin"] = "Full system administrator"
        };

        foreach (var role in requiredRoles)
        {
            if (!await db.Roles.AnyAsync(
                r => r.Name == role.Key, cancellationToken))
            {
                db.Roles.Add(new Role
                {
                    Name = role.Key,
                    Description = role.Value
                });
            }
        }

        // Создаём стандартный отдел.
        if (!await db.Departments.AnyAsync(
            d => d.Name == "Unassigned", cancellationToken))
        {
            db.Departments.Add(new Department
            {
                Name = "Unassigned",
                Description = "Default department for unassigned users."
            });
        }

        // Создаём стандартную должность.
        if (!await db.Positions.AnyAsync(
            p => p.Name == "Unassigned", cancellationToken))
        {
            db.Positions.Add(new Position
            {
                Name = "Unassigned",
                Description = "Default position for unassigned users."
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        // Читаем настройки первоначального администратора.
        var username = configuration["BootstrapAdmin:Username"];
        var email = configuration["BootstrapAdmin:Email"];
        var password = configuration["BootstrapAdmin:Password"];
        var firstName = configuration["BootstrapAdmin:FirstName"];
        var lastName = configuration["BootstrapAdmin:LastName"];

        var settings = new[]
        {
            username, email, password, firstName, lastName
        };

        // Если настройки не заданы, создание администратора пропускается.
        if (settings.All(string.IsNullOrWhiteSpace))
            return;

        // Если настройки заданы частично, останавливаем запуск.
        if (settings.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidOperationException(
                "BootstrapAdmin: необходимо задать все пять параметров.");
        }

        // Не создаём повторного администратора.
        var adminExists = await db.Accounts
            .AnyAsync(a => a.Role.Name == "Admin", cancellationToken);

        if (adminExists)
            return;

        // Проверяем уникальность логина и email.
        if (await db.Accounts.AnyAsync(
            a => a.Username.ToLower() == username!.ToLower(),
            cancellationToken))
        {
            throw new InvalidOperationException(
                "BootstrapAdmin: указанный логин уже занят.");
        }

        if (await db.AppUsers.AnyAsync(
            u => u.Email.ToLower() == email!.ToLower(),
            cancellationToken))
        {
            throw new InvalidOperationException(
                "BootstrapAdmin: указанный email уже занят.");
        }

        var adminRole = await db.Roles
            .FirstAsync(r => r.Name == "Admin", cancellationToken);

        // Создаём административный отдел при необходимости.
        var department = await db.Departments
            .FirstOrDefaultAsync(
                d => d.Name == "Administration", cancellationToken);

        if (department is null)
        {
            department = new Department
            {
                Name = "Administration",
                Description = "System administration department."
            };

            db.Departments.Add(department);
        }

        // Создаём административную должность при необходимости.
        var position = await db.Positions
            .FirstOrDefaultAsync(
                p => p.Name == "System Administrator", cancellationToken);

        if (position is null)
        {
            position = new Position
            {
                Name = "System Administrator",
                Description = "Full system administrator."
            };

            db.Positions.Add(position);
        }

        await db.SaveChangesAsync(cancellationToken);

        // Создаём пользователя.
        var user = new AppUser
        {
            FirstName = firstName!.Trim(),
            LastName = lastName!.Trim(),
            Email = email!.Trim(),
            DepartmentId = department.Id,
            PositionId = position.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        // Создаём аккаунт администратора.
        var account = new Account
        {
            User = user,
            RoleId = adminRole.Id,
            Username = username!.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        account.PasswordHash = passwordHasher.HashPassword(
            account,
            password!);

        db.Accounts.Add(account);

        await db.SaveChangesAsync(cancellationToken);
    }
}