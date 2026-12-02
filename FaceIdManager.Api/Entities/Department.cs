namespace FaceIdManager.Api.Entities;

public class Department
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public ICollection<AppUser> Users { get; set; } = new List<AppUser>();
}