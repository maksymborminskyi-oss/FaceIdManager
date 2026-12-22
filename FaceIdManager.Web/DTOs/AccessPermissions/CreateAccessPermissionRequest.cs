namespace FaceIdManager.Web.DTOs.AccessPermissions;

public class CreateAccessPermissionRequest
{
    public long UserId { get; set; }

    public long AccessPointId { get; set; }

    public DateTimeOffset ValidFrom { get; set; }

    public DateTimeOffset? ValidUntil { get; set; }
}
