using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Api.DTOs.Roles;

public class UpdateRoleRequest
{
    [Required]
    [StringLength(50, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}