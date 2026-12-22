using System.Net.Http.Json;
using FaceIdManager.Web.DTOs.AccessPoints;

namespace FaceIdManager.Web.Services;

public class AccessPointsApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthorizedApiClient _authorizedApi;

    public AccessPointsApiClient(
        HttpClient httpClient,
        AuthorizedApiClient authorizedApi)
    {
        _httpClient = httpClient;
        _authorizedApi = authorizedApi;
    }

    public Task<List<AccessPointResponse>> GetAccessPointsAsync(
        CancellationToken cancellationToken = default)
    {
        return GetAsync<List<AccessPointResponse>>(
            "api/access-points", cancellationToken);
    }

    public Task<AccessPointResponse> GetAccessPointAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        return GetAsync<AccessPointResponse>(
            $"api/access-points/{id}", cancellationToken);
    }

    public Task CreateAccessPointAsync(
        CreateAccessPointRequest request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync(
            HttpMethod.Post, "api/access-points", request, cancellationToken);
    }

    public Task UpdateAccessPointAsync(
        long id,
        UpdateAccessPointRequest request,
        CancellationToken cancellationToken = default)
    {
        return SendAsync(
            HttpMethod.Put, $"api/access-points/{id}", request, cancellationToken);
    }

    public Task DeleteAccessPointAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        return SendAsync(
            HttpMethod.Delete, $"api/access-points/{id}", null, cancellationToken);
    }

    private async Task<T> GetAsync<T>(
        string url,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);

        using var response = await _authorizedApi.SendAsync(
            _httpClient, request, cancellationToken);

        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<T>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException(
                $"API returned an empty response for {url}.");
    }

    private async Task SendAsync(
        HttpMethod method,
        string url,
        object? content,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, url);

        if (content is not null)
            request.Content = JsonContent.Create(content);

        using var response = await _authorizedApi.SendAsync(
            _httpClient, request, cancellationToken);

        await EnsureSuccessAsync(response);
    }

    private static Task EnsureSuccessAsync(
        HttpResponseMessage response)
    {
        return ApiErrorHandler.EnsureSuccessAsync(response);
    }
}