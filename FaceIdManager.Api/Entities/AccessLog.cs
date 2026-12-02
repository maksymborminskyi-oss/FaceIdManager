namespace FaceIdManager.Api.Entities;

public class AccessLog
{
    public long Id { get; set; }
    public long AccessPointId { get; set; }
    public short StatusId { get; set; }
    public long? UserId { get; set; }
    public double? SimilarityScore { get; set; }
    public DateTime Timestamp { get; set; }
    public AccessPoint AccessPoint { get; set; } = null!;
    public AccessLogStatus Status { get; set; } = null!;
    public AppUser? User { get; set; }
}