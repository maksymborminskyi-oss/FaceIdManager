using System.Net.Http.Json;
using FaceIdManager.Web.DTOs.AccessLogs;

namespace FaceIdManager.Web.Services;

public class AccessLogsApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthorizedApiClient _authorizedApi;

    public AccessLogsApiClient(
        HttpClient httpClient,
        AuthorizedApiClient authorizedApi)
    {
        _httpClient = httpClient;
        _authorizedApi = authorizedApi;
    }

    public async Task<List<AccessLogResponse>> GetAccessLogsAsync(
        long? userId = null,
        long? accessPointId = null,
        short? statusId = null,
        DateTime? from = null,
        DateTime? to = null,
        CancellationToken cancellationToken = default)
    {
        var parameters = new List<string>();

        if (userId.HasValue)
            parameters.Add($"userId={userId.Value}");

        if (accessPointId.HasValue)
            parameters.Add($"accessPointId={accessPointId.Value}");

        if (statusId.HasValue)
            parameters.Add($"statusId={statusId.Value}");

        if (from.HasValue)
            parameters.Add($"from={Uri.EscapeDataString(from.Value.ToString("O"))}");

        if (to.HasValue)
            parameters.Add($"to={Uri.EscapeDataString(to.Value.ToString("O"))}");

        var url = "api/access-logs";

        if (parameters.Count > 0)
            url += "?" + string.Join("&", parameters);

        using var request = new HttpRequestMessage(HttpMethod.Get, url);

        using var response = await _authorizedApi.SendAsync(
            _httpClient, request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();

            throw new HttpRequestException(
                $"API request failed. Status: {(int)response.StatusCode} " +
                $"({response.StatusCode}). Details: {errorContent}",
                null,
                response.StatusCode);
        }

        return await response.Content.ReadFromJsonAsync<List<AccessLogResponse>>(
            cancellationToken: cancellationToken) ?? [];
    }
}