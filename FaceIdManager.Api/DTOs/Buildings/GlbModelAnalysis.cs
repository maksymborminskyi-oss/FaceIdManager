namespace FaceIdManager.Api.DTOs.Buildings;

public class GlbModelAnalysis
{
    public string? BuildingCode { get; set; }

    public string? BuildingName { get; set; }

    public int SchemaVersion { get; set; }

    public List<GlbAccessPointMetadata> AccessPoints { get; set; } = [];

    public List<string> Warnings { get; set; } = [];

    public List<string> Errors { get; set; } = [];

    public bool IsValid => Errors.Count == 0;
}