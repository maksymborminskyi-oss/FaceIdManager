namespace FaceIdManager.Api.Entities;

public class AccessPermission
{
    public long Id { get; set; }

    public long UserId { get; set; }
    public long AccessPointId { get; set; }

    public DateTime ValidFrom { get; set; }
    public DateTime? ValidUntil { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public AppUser User { get; set; } = null!;
    public AccessPoint AccessPoint { get; set; } = null!;
}
