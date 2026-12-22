using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Api.DTOs.AccessPoints;

public class UpdateAccessPointRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(255, MinimumLength = 2)]
    public string Location { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public bool IsActive { get; set; }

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