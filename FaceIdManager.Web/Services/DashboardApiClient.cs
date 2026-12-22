using System.Net.Http.Json;
using FaceIdManager.Web.DTOs.Dashboard;

namespace FaceIdManager.Web.Services;

public class DashboardApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthorizedApiClient _authorizedApi;

    public DashboardApiClient(
        HttpClient httpClient,
        AuthorizedApiClient authorizedApi)
    {
        _httpClient = httpClient;
        _authorizedApi = authorizedApi;
    }

    public async Task<DashboardResponse> GetDashboardAsync(
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get, "api/dashboard");

        using var response = await _authorizedApi.SendAsync(
            _httpClient, request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var details = await response.Content.ReadAsStringAsync();

            throw new HttpRequestException(
                $"API error: {(int)response.StatusCode}. {details}",
                null,
                response.StatusCode);
        }

        return await response.Content.ReadFromJsonAsync<DashboardResponse>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException(
                "API returned an empty dashboard response.");
    }
}