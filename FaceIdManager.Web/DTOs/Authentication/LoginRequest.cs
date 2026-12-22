using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Web.DTOs.Authentication;

public class LoginRequest
{
    [Required]
    [StringLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Password { get; set; } = string.Empty;
}
