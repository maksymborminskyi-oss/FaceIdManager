using System.Net.Http.Json;
using FaceIdManager.Web.DTOs.Authentication;

namespace FaceIdManager.Web.Services;

public class RegistrationApiClient
{
    private readonly HttpClient _httpClient;

    public RegistrationApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<RegisterResponse?> RegisterAsync(
        RegisterRequest request)
    {
        var response = await _httpClient.PostAsJsonAsync(
            "api/auth/register", request);

        if (!response.IsSuccessStatusCode)
            return null;

        return await response.Content.ReadFromJsonAsync<RegisterResponse>();
    }
}
