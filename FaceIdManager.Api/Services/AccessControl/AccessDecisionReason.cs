namespace FaceIdManager.Api.Services.AccessControl;

public enum AccessDecisionReason
{
    Granted,

    EmployeeNotFound,
    EmployeeInactive,

    AccessPointNotFound,
    AccessPointInactive,

    PermissionNotFound,
    PermissionInactive,
    PermissionNotYetValid,
    PermissionExpired
}