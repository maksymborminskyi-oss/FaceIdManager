using System.Net.Http.Json;
using FaceIdManager.Web.DTOs.Accounts;

namespace FaceIdManager.Web.Services;

public class RolesApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthorizedApiClient _authorizedApi;

    public RolesApiClient(
        HttpClient httpClient,
        AuthorizedApiClient authorizedApi)
    {
        _httpClient = httpClient;
        _authorizedApi = authorizedApi;
    }

    public async Task<List<RoleResponse>> GetRolesAsync()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get, "api/roles");

        using var response = await _authorizedApi.SendAsync(
            _httpClient, request);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();

            throw new HttpRequestException(
                $"API request failed. Status: {(int)response.StatusCode} " +
                $"({response.StatusCode}). Details: {errorContent}",
                null,
                response.StatusCode);
        }

        return await response.Content.ReadFromJsonAsync<List<RoleResponse>>()
            ?? [];
    }
}