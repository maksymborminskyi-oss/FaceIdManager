namespace FaceIdManager.Api.DTOs.Authentication;

public class RegisterResponse
{
    public long UserId { get; set; }
    public long AccountId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
