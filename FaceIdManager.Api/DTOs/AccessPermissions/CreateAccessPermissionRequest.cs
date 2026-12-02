using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Api.DTOs.AccessPermissions;

public class CreateAccessPermissionRequest
{
    [Required]
    public long UserId { get; set; }

    [Required]
    public long AccessPointId { get; set; }

    [Required]
    public DateTimeOffset ValidFrom { get; set; }

    public DateTimeOffset? ValidUntil { get; set; }
}