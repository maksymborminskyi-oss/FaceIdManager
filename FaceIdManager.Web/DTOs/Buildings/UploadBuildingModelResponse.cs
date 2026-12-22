namespace FaceIdManager.Web.DTOs.Buildings;

public class UploadBuildingModelResponse
{
    public string Status { get; set; } = string.Empty;

    public long BuildingId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string FileHash { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }
}
