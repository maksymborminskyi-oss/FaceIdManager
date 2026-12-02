using System.Text.Json.Serialization;

namespace FaceIdManager.Api.DTOs.Python;

public class DetectedFaceResponse
{
    [JsonPropertyName("bounding_box")]
    public float[] BoundingBox { get; set; } = [];

    [JsonPropertyName("detection_score")]
    public float DetectionScore { get; set; }

    [JsonPropertyName("embedding")]
    public float[] Embedding { get; set; } = [];
}