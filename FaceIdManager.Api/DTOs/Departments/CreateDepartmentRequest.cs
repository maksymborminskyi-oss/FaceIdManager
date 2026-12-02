using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Api.DTOs.Departments;

public class CreateDepartmentRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}