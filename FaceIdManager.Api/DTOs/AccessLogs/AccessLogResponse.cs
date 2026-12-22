namespace FaceIdManager.Api.DTOs.AccessLogs;

public class AccessLogResponse
{
    public long Id { get; set; }

    public long AccessPointId { get; set; }
    public string AccessPointName { get; set; } = string.Empty;

    public short StatusId { get; set; }
    public string StatusName { get; set; } = string.Empty;

    public long? UserId { get; set; }

    public string? UserName { get; set; }

    public double? SimilarityScore { get; set; }

    public DateTime Timestamp { get; set; }
}