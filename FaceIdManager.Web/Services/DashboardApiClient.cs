using System.Net.Http.Json;
using FaceIdManager.Web.DTOs.Dashboard;

namespace FaceIdManager.Web.Services;

public class DashboardApiClient
{
    private readonly HttpClient _httpClient;

    public DashboardApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<DashboardResponse> GetDashboardAsync(
        CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetFromJsonAsync<DashboardResponse>(
            "api/dashboard",
            cancellationToken);

        return response ?? throw new InvalidOperationException(
            "API returned an empty dashboard response.");
    }
}
