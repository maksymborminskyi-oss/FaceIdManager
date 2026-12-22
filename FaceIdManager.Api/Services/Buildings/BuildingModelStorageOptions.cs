namespace FaceIdManager.Api.Services.Buildings;

public class BuildingModelStorageOptions
{
    public const string SectionName = "BuildingModels";

    public string StoragePath { get; set; } =
        "Storage/BuildingModels/Pending";

    public long MaxFileSizeBytes { get; set; } =
        100 * 1024 * 1024;
}
