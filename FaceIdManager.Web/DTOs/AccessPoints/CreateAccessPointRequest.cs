namespace FaceIdManager.Web.DTOs.AccessPoints;

public class CreateAccessPointRequest
{
    public long BuildingId { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public int FloorNumber { get; set; } = 1;

    public float PositionX { get; set; }

    public float PositionZ { get; set; }

    public float RotationY { get; set; }
    public string? ModelNodeName { get; set; }
}
