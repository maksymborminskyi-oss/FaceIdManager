namespace FaceIdManager.Api.DTOs.AccessControl;

public class DoorStatusResponse
{
    public long AccessPointId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public int FloorNumber { get; set; }

    public float PositionX { get; set; }

    public float PositionZ { get; set; }

    public float RotationY { get; set; }

    public string DoorState { get; set; } = "Closed";
}
