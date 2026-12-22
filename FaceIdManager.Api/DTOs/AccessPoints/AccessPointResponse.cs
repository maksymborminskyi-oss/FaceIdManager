namespace FaceIdManager.Api.DTOs.AccessPoints;

public class AccessPointResponse
{
    public long Id { get; set; }

    public long? BuildingId { get; set; }

    public string? BuildingName { get; set; }

    public string? Code { get; set; }

    public string? ModelNodeName { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public int FloorNumber { get; set; }

    public float PositionX { get; set; }

    public float PositionZ { get; set; }

    public float RotationY { get; set; }

    public DateTime CreatedAt { get; set; }

    public bool IsMappedToModel =>
        !string.IsNullOrWhiteSpace(ModelNodeName);
}