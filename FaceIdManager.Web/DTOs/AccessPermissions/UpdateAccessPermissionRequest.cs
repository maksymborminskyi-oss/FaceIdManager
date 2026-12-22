namespace FaceIdManager.Web.DTOs.AccessPermissions;

public class UpdateAccessPermissionRequest
{
    public DateTimeOffset ValidFrom { get; set; }

    public DateTimeOffset? ValidUntil { get; set; }

    public bool IsActive { get; set; }
}
