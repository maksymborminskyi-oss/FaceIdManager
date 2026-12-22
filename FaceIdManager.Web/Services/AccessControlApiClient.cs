using System.Net.Http.Json;
using FaceIdManager.Web.DTOs.AccessControl;

namespace FaceIdManager.Web.Services;

public class AccessControlApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthorizedApiClient _authorizedApi;

    public AccessControlApiClient(
        HttpClient httpClient,
        AuthorizedApiClient authorizedApi)
    {
        _httpClient = httpClient;
        _authorizedApi = authorizedApi;
    }

    public async Task<List<DoorStatusResponse>> GetDoorStatesAsync(
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get, "api/access-controller/states");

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

        return await response.Content.ReadFromJsonAsync<List<DoorStatusResponse>>(
            cancellationToken: cancellationToken) ?? [];
    }
}