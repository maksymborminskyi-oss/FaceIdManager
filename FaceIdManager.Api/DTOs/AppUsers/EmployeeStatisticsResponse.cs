namespace FaceIdManager.Api.DTOs.AppUsers;

public class EmployeeStatisticsResponse
{
    public int TotalUsers { get; set; }

    public int ActiveUsers { get; set; }

    public int InactiveUsers { get; set; }
}
