using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Api.DTOs.Authentication;

public class LoginRequest
{
    [Required]
    [StringLength(100)]
    public string Username { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Password { get; set; } = string.Empty;
}