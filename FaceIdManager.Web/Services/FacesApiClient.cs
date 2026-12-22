using System.Net.Http.Json;
using FaceIdManager.Web.DTOs.Faces;

namespace FaceIdManager.Web.Services;

public class FacesApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthorizedApiClient _authorizedApi;

    public FacesApiClient(
        HttpClient httpClient,
        AuthorizedApiClient authorizedApi)
    {
        _httpClient = httpClient;
        _authorizedApi = authorizedApi;
    }

    public async Task<List<FaceResponse>> GetFacesAsync(
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get, "api/faces");

        using var response = await _authorizedApi.SendAsync(
            _httpClient, request, cancellationToken);

        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<List<FaceResponse>>(
            cancellationToken: cancellationToken) ?? [];
    }

    public async Task<FaceResponse> CreateFaceAsync(
        long userId,
        Stream photoStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post, "api/faces");

        var content = new MultipartFormDataContent();

        content.Add(new StreamContent(photoStream), "Photo", fileName);
        content.Add(new StringContent(userId.ToString()), "UserId");

        request.Content = content;

        using var response = await _authorizedApi.SendAsync(
            _httpClient, request, cancellationToken);

        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<FaceResponse>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException(
                "API returned an empty face response.");
    }

    public async Task DeleteFaceAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Delete, $"api/faces/{id}");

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