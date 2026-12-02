using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Api.DTOs.AccessPoints;

public class CreateAccessPointRequest
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string Location { get; set; } = string.Empty;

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
}