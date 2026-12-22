namespace FaceIdManager.Web.DTOs.Buildings;

public class ConfirmBuildingModelResponse
{
    public string Status { get; set; } = string.Empty;

    public long BuildingId { get; set; }

    public string BuildingCode { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string UploadedFileName { get; set; } = string.Empty;

    public string FileHash { get; set; } = string.Empty;

    public int CreatedAccessPoints { get; set; }

    public int UpdatedAccessPoints { get; set; }

    public long ActiveModelId { get; set; }
}
