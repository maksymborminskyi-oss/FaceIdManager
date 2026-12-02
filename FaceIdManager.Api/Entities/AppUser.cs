namespace FaceIdManager.Api.Entities;

public class AppUser
{
    public long Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string Email { get; set; } = string.Empty;
    public long DepartmentId { get; set; }
    public long PositionId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public Department Department { get; set; } = null!;
    public Position Position { get; set; } = null!;
    public Account? Account { get; set; }
    public ICollection<Face> Faces { get; set; } = new List<Face>();
    public ICollection<AccessLog> AccessLogs { get; set; } = 
        new List<AccessLog>(); 
    public ICollection<AccessPermission> AccessPermissions { get; set; } =
        new List<AccessPermission>();
}
