namespace FaceIdManager.Api.DTOs.Accounts;

public class ChangeMyPasswordRequest
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}
