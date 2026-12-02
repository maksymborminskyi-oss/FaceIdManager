namespace FaceIdManager.Api.Entities;

public class AccessLogStatus
{
    public short Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ICollection<AccessLog> AccessLogs { get; set; } = 
        new List<AccessLog>();
}