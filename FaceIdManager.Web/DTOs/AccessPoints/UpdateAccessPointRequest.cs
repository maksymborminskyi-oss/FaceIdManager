namespace FaceIdManager.Web.DTOs.AccessPoints;

public class UpdateAccessPointRequest
{
    public string Name { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public int FloorNumber { get; set; } = 1;

    public float PositionX { get; set; }

    public float PositionZ { get; set; }

    public float RotationY { get; set; }
    public string? ModelNodeName { get; set; }
}
