using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Web.DTOs.Positions;

public class CreatePositionRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}