using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Api.DTOs.Buildings;

public class CreateBuildingRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    [RegularExpression(
        @"^[A-Za-z0-9_-]+$",
        ErrorMessage = "Code can contain only letters, digits, underscores and hyphens.")]
    public string Code { get; set; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(255, MinimumLength = 2)]
    public string Location { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
