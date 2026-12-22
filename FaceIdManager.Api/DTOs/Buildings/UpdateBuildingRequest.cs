using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Api.DTOs.Buildings;

public class UpdateBuildingRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(255, MinimumLength = 2)]
    public string Location { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}
