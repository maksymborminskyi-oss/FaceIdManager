using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Web.DTOs.Employees;

public class UpdateEmployeeRequest
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string LastName { get; set; } = string.Empty;

    [StringLength(100)]
    public string? MiddleName { get; set; }

    [Required]
    [EmailAddress]
    [StringLength(255)]
    public string Email { get; set; } = string.Empty;

    [Range(1, long.MaxValue)]
    public long DepartmentId { get; set; }

    [Range(1, long.MaxValue)]
    public long PositionId { get; set; }

    public bool IsActive { get; set; }
}
