namespace FaceIdManager.Web.DTOs.Authentication;

public class LoginResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }

    public long AccountId { get; set; }
    public long UserId { get; set; }

    public string Username { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
}
