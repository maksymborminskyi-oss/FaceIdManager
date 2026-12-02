namespace FaceIdManager.Web.DTOs.Employees;

public class EmployeeResponse
{
    public long Id { get; set; }

    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }

    public string Email { get; set; } = string.Empty;

    public long DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;

    public long PositionId { get; set; }
    public string PositionName { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public string FullName =>
        string.IsNullOrWhiteSpace(MiddleName)
            ? $"{LastName} {FirstName}"
            : $"{LastName} {FirstName} {MiddleName}";
}
