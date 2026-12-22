namespace FaceIdManager.Api.DTOs.Dashboard;

public class DashboardResponse
{
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }

    public int TotalFaces { get; set; }

    public int ActiveAccessPoints { get; set; }

    public int TodayAccessAttempts { get; set; }
    public int TodaySuccessfulAttempts { get; set; }
    public int TodayFailedAttempts { get; set; }

    public int TodayAccessDeniedAttempts { get; set; }
    public int TodayNotFoundAttempts { get; set; }
    public int TodayTechnicalErrors { get; set; }

    public List<RecentAccessLogResponse> RecentLogs { get; set; } = [];
}

public class RecentAccessLogResponse
{
    public long Id { get; set; }

    public string AccessPointName { get; set; } = string.Empty;

    public string StatusName { get; set; } = string.Empty;

    public string? UserFullName { get; set; }

    public DateTime Timestamp { get; set; }

    public double? SimilarityScore { get; set; }
}
