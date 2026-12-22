namespace FaceIdManager.Web.DTOs.Positions;

public class PositionResponse
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Desctiption { get; set; }
    public DateTime CreatedAt { get; set; }
}