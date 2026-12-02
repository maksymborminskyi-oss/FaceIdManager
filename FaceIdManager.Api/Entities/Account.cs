namespace FaceIdManager.Api.Entities;

public class Account
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long RoleId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public AppUser User { get; set; } = null!;
    public Role Role { get; set; } = null!;
}