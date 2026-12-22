using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Web.DTOs.Buildings;

public class CreateBuildingRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    [RegularExpression(
        @"^[A-Za-z0-9_-]+$",
        ErrorMessage = "Код может содержать только латинские буквы, цифры, _ и -.")]
    public string Code { get; set; } = string.Empty;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(255, MinimumLength = 2)]
    public string Location { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
