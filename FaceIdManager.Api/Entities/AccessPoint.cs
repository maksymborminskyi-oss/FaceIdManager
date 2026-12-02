namespace FaceIdManager.Api.Entities;

public class AccessPoint
{
    public long Id { get; set; }

    public long? BuildingId { get; set; }

    public string? Code { get; set; }

    public string? ModelNodeName { get; set; }

    public FaceIdManager.Api.Entities.Buildings.Building? Building { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public int FloorNumber { get; set; } = 1;

    public float PositionX { get; set; }

    public float PositionZ { get; set; }

    public float RotationY { get; set; }

    public DateTime CreatedAt { get; set; }

    public ICollection<AccessLog> AccessLogs { get; set; } =
        new List<AccessLog>();

    public ICollection<AccessPermission> AccessPermissions { get; set; } =
        new List<AccessPermission>();
}