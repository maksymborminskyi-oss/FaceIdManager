namespace FaceIdManager.Web.DTOs.FaceRecognition;

public class IdentifyFaceResponse
{
    public bool IsRecognized { get; set; }
    public long? UserId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public double? Similarity { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public string FullName =>
        $"{LastName} {FirstName}".Trim();
}