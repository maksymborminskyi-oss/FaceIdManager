namespace FaceIdManager.Api.DTOs.Buildings;

public class GlbAccessPointMetadata
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string NodeName { get; set; } = string.Empty;

    public int FloorNumber { get; set; }

    public bool IsEnabled { get; set; }

    public float PositionX { get; set; }

    public float PositionY { get; set; }

    public float PositionZ { get; set; }

    public float RotationY { get; set; }
}