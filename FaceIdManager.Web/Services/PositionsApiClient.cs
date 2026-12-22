using System.Net.Http.Json;
using FaceIdManager.Web.DTOs.Positions;

namespace FaceIdManager.Web.Services;

public class PositionsApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthorizedApiClient _authorizedApi;

    public PositionsApiClient(
        HttpClient httpClient,
        AuthorizedApiClient authorizedApi)
    {
        _httpClient = httpClient;
        _authorizedApi = authorizedApi;
    }

    public Task<List<PositionResponse>> GetPositionsAsync(
        CancellationToken cancellationToken = default)
    {
        return GetAsync<List<PositionResponse>>(
            "api/positions", cancellationToken);
    }

    public Task<PositionResponse> GetPositionAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        return GetAsync<PositionResponse>(
            $"api/positions/{id}", cancellationToken);
    }

    public async Task<PositionResponse> CreatePositionAsync(
        CreatePositionRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Post, "api/positions", request, cancellationToken);

        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<PositionResponse>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException(
                "API returned an empty position response.");
    }

    public async Task UpdatePositionAsync(
        long id,
        UpdatePositionRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Put, $"api/positions/{id}", request, cancellationToken);

        await EnsureSuccessAsync(response);
    }

    public async Task DeletePositionAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Delete, $"api/positions/{id}", null, cancellationToken);

        await EnsureSuccessAsync(response);
    }

    private async Task<T> GetAsync<T>(
        string url,
        CancellationToken cancellationToken)
    {
        using var response = await SendAsync(
            HttpMethod.Get, url, null, cancellationToken);

        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<T>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException(
                $"API returned an empty response for {url}.");
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        object? content,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, url);

        if (content is not null)
            request.Content = JsonContent.Create(content);

        return await _authorizedApi.SendAsync(
            _httpClient, request, cancellationToken);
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