namespace FaceIdManager.Api.DTOs.Buildings;

public class BuildingDetailsResponse
{
    public long Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public BuildingModelInfo? ActiveModel { get; set; }

    public List<BuildingAccessPointInfo> AccessPoints { get; set; } = [];
}

public class BuildingModelInfo
{
    public long Id { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string FileHash { get; set; } = string.Empty;

    public DateTime UploadedAt { get; set; }
}

public class BuildingAccessPointInfo
{
    public long Id { get; set; }

    public string? Code { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public int FloorNumber { get; set; }

    public float PositionX { get; set; }

    public float PositionZ { get; set; }

    public float RotationY { get; set; }

    public string? ModelNodeName { get; set; }

    public bool IsMappedToModel => !string.IsNullOrWhiteSpace(ModelNodeName);
}
