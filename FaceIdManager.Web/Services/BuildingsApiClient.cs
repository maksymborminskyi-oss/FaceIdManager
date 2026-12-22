using System.Net.Http.Json;
using FaceIdManager.Web.DTOs.Buildings;

namespace FaceIdManager.Web.Services;

public class BuildingsApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthorizedApiClient _authorizedApi;

    public BuildingsApiClient(
        HttpClient httpClient,
        AuthorizedApiClient authorizedApi)
    {
        _httpClient = httpClient;
        _authorizedApi = authorizedApi;
    }

    public async Task<List<BuildingResponse>> GetBuildingsAsync(
        CancellationToken cancellationToken = default)
    {
        return await GetAsync<List<BuildingResponse>>(
            "api/buildings", cancellationToken);
    }

    public async Task<BuildingDetailsResponse> GetBuildingAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        return await GetAsync<BuildingDetailsResponse>(
            $"api/buildings/{id}", cancellationToken);
    }

    public async Task<BuildingResponse> CreateBuildingAsync(
        CreateBuildingRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Post, "api/buildings", request, cancellationToken);

        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<BuildingResponse>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException(
                "API returned an empty building response.");
    }

    public async Task UpdateBuildingAsync(
        long id,
        UpdateBuildingRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Put, $"api/buildings/{id}", request, cancellationToken);

        await EnsureSuccessAsync(response);
    }

    public async Task<int> DetachAccessPointsAsync(
        long buildingId,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Post,
            $"api/buildings/{buildingId}/detach-access-points",
            null,
            cancellationToken);

        await EnsureSuccessAsync(response);

        var result = await response.Content.ReadFromJsonAsync<DetachAccessPointsResponse>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException(
                "API returned an empty detach access points response.");

        return result.DetachedCount;
    }

    public async Task DeleteBuildingAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Delete, $"api/buildings/{id}", null, cancellationToken);

        await EnsureSuccessAsync(response);
    }

    public async Task DeleteBuildingModelAsync(
        long buildingId,
        long modelId,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Delete,
            $"api/buildings/{buildingId}/models/{modelId}",
            null,
            cancellationToken);

        await EnsureSuccessAsync(response);
    }

    public async Task<UploadBuildingModelResponse> UploadModelAsync(
        long buildingId,
        Stream fileStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new StreamContent(fileStream), "file", fileName);

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/buildings/{buildingId}/models/upload")
        {
            Content = content
        };

        using var response = await _authorizedApi.SendAsync(
            _httpClient, request, cancellationToken);

        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<UploadBuildingModelResponse>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException(
                "API returned an empty upload response.");
    }

    public async Task<AnalyzeBuildingModelResponse> AnalyzeModelAsync(
        long buildingId,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        var encodedFileName = Uri.EscapeDataString(fileName);

        using var response = await SendAsync(
            HttpMethod.Post,
            $"api/buildings/{buildingId}/models/{encodedFileName}/analyze",
            null,
            cancellationToken);

        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<AnalyzeBuildingModelResponse>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException(
                "API returned an empty analysis response.");
    }

    public async Task<ConfirmBuildingModelResponse> ConfirmModelAsync(
        long buildingId,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        var encodedFileName = Uri.EscapeDataString(fileName);

        using var response = await SendAsync(
            HttpMethod.Post,
            $"api/buildings/{buildingId}/models/{encodedFileName}/confirm",
            null,
            cancellationToken);

        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<ConfirmBuildingModelResponse>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException(
                "API returned an empty confirmation response.");
    }

    public async Task<(byte[] Content, string ContentType)> GetActiveModelFileAsync(
        long buildingId,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/buildings/{buildingId}/models/active/file");

        request.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", accessToken);

        using var response = await _httpClient.SendAsync(
            request, cancellationToken);

        await EnsureSuccessAsync(response);

        var content = await response.Content.ReadAsByteArrayAsync(
            cancellationToken);

        var contentType = response.Content.Headers.ContentType?.MediaType
            ?? "model/gltf-binary";

        return (content, contentType);
    }

    public string GetActiveModelUrl(long buildingId)
    {
        return $"/building-models/{buildingId}/active";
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