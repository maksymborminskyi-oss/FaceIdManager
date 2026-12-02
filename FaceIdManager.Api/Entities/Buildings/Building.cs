using FaceIdManager.Api.Entities;

namespace FaceIdManager.Api.Entities.Buildings;

public class Building
{
    public long Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public ICollection<BuildingModel> Models { get; set; } =
        new List<BuildingModel>();

    public ICollection<AccessPoint> AccessPoints { get; set; } =
        new List<AccessPoint>();
}
