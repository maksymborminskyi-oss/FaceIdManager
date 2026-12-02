namespace FaceIdManager.Api.Entities.Buildings;

public class BuildingModel
{
    public long Id { get; set; }

    public long BuildingId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string FilePath { get; set; } = string.Empty;

    public string FileHash { get; set; } = string.Empty;

    public DateTime UploadedAt { get; set; }

    public bool IsActive { get; set; } = true;

    public FaceIdManager.Api.Entities.Buildings.Building Building { get; set; } = null!;
}