using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Api.DTOs.Faces;

public class CreateFaceRequest
{
    [Required]
    public long UserId { get; set; }
    
    [Required]
    public IFormFile Photo { get; set; } = null!; 
}