using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Api.DTOs.AccessPoints;

public class CreateAccessPointRequest
{
    [Required]
    [Range(1, long.MaxValue)]
    public long BuildingId { get; set; }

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

    [StringLength(1000)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    [Range(1, 100)]
    public int FloorNumber { get; set; } = 1;

    [Range(-100, 100)]
    public float PositionX { get; set; }

    [Range(-100, 100)]
    public float PositionZ { get; set; }

    [Range(0, 360)]
    public float RotationY { get; set; }

    [StringLength(255)]
    public string? ModelNodeName { get; set; }
}