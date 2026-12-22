namespace FaceIdManager.Web.DTOs.Buildings;

public class AnalyzeBuildingModelResponse
{
    public long BuildingId { get; set; }

    public string BuildingCode { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public GlbModelAnalysisDto Analysis { get; set; } = new();
}

public class GlbModelAnalysisDto
{
    public string? BuildingCode { get; set; }

    public string? BuildingName { get; set; }

    public int SchemaVersion { get; set; }

    public List<GlbAccessPointMetadataDto> AccessPoints { get; set; } = [];

    public List<string> Warnings { get; set; } = [];

    public List<string> Errors { get; set; } = [];

    public bool IsValid { get; set; }
}

public class GlbAccessPointMetadataDto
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
