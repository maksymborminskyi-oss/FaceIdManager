using FaceIdManager.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace FaceIdManager.Api.Services.AccessControl;

public class AccessDecisionService
{
    private readonly AppDbContext _dbContext;

    public AccessDecisionService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<AccessDecisionResult> EvaluateAsync(
        long userId,
        long accessPointId,
        CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.AppUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(
                u => u.Id == userId,
                cancellationToken);

        if (user is null)
        {
            return Deny(
                AccessDecisionReason.EmployeeNotFound,
                "Employee was not found.");
        }

        var accessPoint = await _dbContext.AccessPoints
            .AsNoTracking()
            .FirstOrDefaultAsync(
                p => p.Id == accessPointId,
                cancellationToken);

        if (accessPoint is null)
        {
            return Deny(
                AccessDecisionReason.AccessPointNotFound,
                "Access point was not found.");
        }

        if (!user.IsActive)
        {
            return Deny(
                AccessDecisionReason.EmployeeInactive,
                "Employee is inactive.");
        }

        if (!accessPoint.IsActive)
        {
            return Deny(
                AccessDecisionReason.AccessPointInactive,
                "Access point is inactive.");
        }

        var permission = await _dbContext.AccessPermissions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                p => p.UserId == userId &&
                     p.AccessPointId == accessPointId,
                cancellationToken);

        if (permission is null)
        {
            return Deny(
                AccessDecisionReason.PermissionNotFound,
                "Employee has no permission for this access point.");
        }

        if (!permission.IsActive)
        {
            return Deny(
                AccessDecisionReason.PermissionInactive,
                "Permission is inactive.");
        }

        var now = DateTime.UtcNow;

        if (now < permission.ValidFrom)
        {
            return Deny(
                AccessDecisionReason.PermissionNotYetValid,
                "Permission validity period has not started.");
        }

        if (permission.ValidUntil.HasValue &&
            now > permission.ValidUntil.Value)
        {
            return Deny(
                AccessDecisionReason.PermissionExpired,
                "Permission has expired.");
        }

        return new AccessDecisionResult(
            AccessDecision.AccessGranted,
            AccessDecisionReason.Granted,
            "Access granted.");
    }

    private static AccessDecisionResult Deny(
        AccessDecisionReason reason,
        string message)
    {
        return new AccessDecisionResult(
            AccessDecision.AccessDenied,
            reason,
            message);
    }
}