namespace FaceIdManager.Api.DTOs.Buildings;

public class BuildingResponse
{
    public long Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public int AccessPointsCount { get; set; }

    public bool HasActiveModel { get; set; }

    public DateTime? ModelUploadedAt { get; set; }
}
