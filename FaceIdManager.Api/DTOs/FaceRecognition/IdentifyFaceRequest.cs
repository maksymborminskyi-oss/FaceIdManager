using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace FaceIdManager.Api.DTOs.FaceRecognition;

public class IdentifyFaceRequest
{
    [Required]
    public IFormFile Photo { get; set; } = null!;

    [Range(1, long.MaxValue)]
    public long AccessPointId { get; set; }
}

