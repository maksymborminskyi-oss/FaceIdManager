using FaceIdManager.Web.DTOs.FaceRecognition;
using System.Net.Http.Json;

namespace FaceIdManager.Web.Services;

public class FaceRecognitionApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthorizedApiClient _authorizedApi;

    public FaceRecognitionApiClient(
        HttpClient httpClient,
        AuthorizedApiClient authorizedApi)
    {
        _httpClient = httpClient;
        _authorizedApi = authorizedApi;
    }

    public async Task<IdentifyFaceResponse> IdentifyAsync(
        long accessPointId,
        Stream photoStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            "api/face-recognition/identify");

        using var content = new MultipartFormDataContent();

        content.Add(
            new StreamContent(photoStream),
            "Photo",
            fileName);

        content.Add(
            new StringContent(accessPointId.ToString()),
            "AccessPointId");

        request.Content = content;

        using var response = await _authorizedApi.SendAsync(
            _httpClient,
            request,
            cancellationToken);

        var result = await response.Content
            .ReadFromJsonAsync<IdentifyFaceResponse>(
                cancellationToken: cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                result?.Message ??
                $"Ошибка распознавания: {(int)response.StatusCode}",
                null,
                response.StatusCode);
        }

        return result ?? throw new InvalidOperationException(
            "API вернул пустой ответ.");
    }
}