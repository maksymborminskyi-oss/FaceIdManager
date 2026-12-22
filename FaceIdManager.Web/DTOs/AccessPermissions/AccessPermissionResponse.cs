namespace FaceIdManager.Web.DTOs.AccessPermissions;

public class AccessPermissionResponse
{
    public long Id { get; set; }

    public long UserId { get; set; }
    public string UserFullName { get; set; } = string.Empty;

    public long AccessPointId { get; set; }
    public string AccessPointName { get; set; } = string.Empty;

    public DateTime ValidFrom { get; set; }
    public DateTime? ValidUntil { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
}
