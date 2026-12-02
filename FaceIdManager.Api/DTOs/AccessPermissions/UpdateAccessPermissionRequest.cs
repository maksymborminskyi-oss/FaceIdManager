using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Api.DTOs.AccessPermissions;

public class UpdateAccessPermissionRequest
{
    [Required]
    public DateTimeOffset ValidFrom { get; set; }

    public DateTimeOffset? ValidUntil { get; set; }

    public bool IsActive { get; set; }
}