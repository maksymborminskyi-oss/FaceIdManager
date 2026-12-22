using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Web.DTOs.Accounts;

public class CreateAccountRequest
{
    public long UserId { get; set; }

    public long RoleId { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}
