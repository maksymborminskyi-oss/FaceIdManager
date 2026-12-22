using System.Net.Http.Json;
using FaceIdManager.Web.DTOs.AccessPermissions;

namespace FaceIdManager.Web.Services;

public class AccessPermissionsApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthorizedApiClient _authorizedApi;

    public AccessPermissionsApiClient(
        HttpClient httpClient,
        AuthorizedApiClient authorizedApi)
    {
        _httpClient = httpClient;
        _authorizedApi = authorizedApi;
    }

    public async Task<List<AccessPermissionResponse>> GetMyPermissionsAsync(
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "api/access-permissions/me");

        using var response = await _authorizedApi.SendAsync(
            _httpClient,
            request,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();

            throw new HttpRequestException(
                $"API request failed. " +
                $"Status: {(int)response.StatusCode} ({response.StatusCode}). " +
                $"Details: {errorContent}",
                null,
                response.StatusCode);
        }

        return await response.Content.ReadFromJsonAsync<List<AccessPermissionResponse>>(
            cancellationToken: cancellationToken)
            ?? [];
    }

    public async Task<List<AccessPermissionResponse>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get, "api/access-permissions");

        using var response = await _authorizedApi.SendAsync(
            _httpClient, request, cancellationToken);

        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<List<AccessPermissionResponse>>(
            cancellationToken: cancellationToken) ?? [];
    }

    public async Task<AccessPermissionResponse> CreateAsync(
        CreateAccessPermissionRequest model,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post, "api/access-permissions")
        {
            Content = JsonContent.Create(model)
        };

        using var response = await _authorizedApi.SendAsync(
            _httpClient, request, cancellationToken);

        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<AccessPermissionResponse>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("API returned an empty response.");
    }

    public async Task UpdateAsync(
        long id,
        UpdateAccessPermissionRequest model,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Put, $"api/access-permissions/{id}")
        {
            Content = JsonContent.Create(model)
        };

        using var response = await _authorizedApi.SendAsync(
            _httpClient, request, cancellationToken);

        await EnsureSuccessAsync(response);
    }

    public async Task RevokeAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Patch, $"api/access-permissions/{id}/revoke");

        using var response = await _authorizedApi.SendAsync(
            _httpClient, request, cancellationToken);

        await EnsureSuccessAsync(response);
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return;

        var errorContent = await response.Content.ReadAsStringAsync();

        throw new HttpRequestException(
            $"API request failed. Status: {(int)response.StatusCode} " +
            $"({response.StatusCode}). Details: {errorContent}",
            null,
            response.StatusCode);
    }
}