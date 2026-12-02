namespace FaceIdManager.Api.DTOs.Accounts;

public class UpdateAccountRequest
{
    public long RoleId { get; set; } 
    public string Username { get; set; } = string.Empty;
    public string? Password { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}