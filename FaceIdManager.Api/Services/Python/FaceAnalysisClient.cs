using System.Net.Http.Headers;
using System.Net.Http.Json;
using FaceIdManager.Api.DTOs.Python;

namespace FaceIdManager.Api.Services.Python;

public class FaceAnalysisClient
{
    private readonly HttpClient _httpClient;

    public FaceAnalysisClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<FaceAnalysisResponse> AnalyzeAsync(
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent();

        await using var fileStream = file.OpenReadStream();
        using var fileContent = new StreamContent(fileStream);

        var extension = Path.GetExtension(file.FileName)
            .ToLowerInvariant();

        var mediaType = extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            _ => throw new ArgumentException(
                "Only JPG and PNG images are supported.",
                nameof(file))
        };

        fileContent.Headers.ContentType =
            new MediaTypeHeaderValue(mediaType);

        content.Add(fileContent, "file", file.FileName);

        using var response = await _httpClient.PostAsync(
            "/api/faces/analyze",
            content,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(
                cancellationToken);

            throw new HttpRequestException(
                $"Python service returned {(int)response.StatusCode} " +
                $"({response.StatusCode}): {errorBody}",
                null,
                response.StatusCode);
        }

        var result = await response.Content.ReadFromJsonAsync<FaceAnalysisResponse>(
            cancellationToken);

        return result ?? throw new InvalidOperationException(
            "Python service returned an empty response.");
    }
}