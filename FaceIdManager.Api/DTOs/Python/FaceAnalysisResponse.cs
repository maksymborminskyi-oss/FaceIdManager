using System.Text.Json.Serialization;

namespace FaceIdManager.Api.DTOs.Python;

public class FaceAnalysisResponse
{
    [JsonPropertyName("faces_detected")]
    public int FacesDetected { get; set; }

    [JsonPropertyName("faces")]
    public List<DetectedFaceResponse> Faces { get; set; } = [];
}