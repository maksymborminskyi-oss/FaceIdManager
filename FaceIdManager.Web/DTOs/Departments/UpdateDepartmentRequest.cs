using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Web.DTOs.Departments;

public class UpdateDepartmentRequest
{
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}