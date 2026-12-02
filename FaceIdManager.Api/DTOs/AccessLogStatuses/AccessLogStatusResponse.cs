namespace FaceIdManager.Api.DTOs.AccessLogStatuses;

public class AccessLogStatusResponse
{
    public short Id { get; set; }
    public string Name { get; set; } = string.Empty;    
    public string? Description { get; set; }
}