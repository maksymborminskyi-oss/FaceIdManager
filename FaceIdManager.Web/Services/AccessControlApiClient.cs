using System.Net.Http.Json;
using FaceIdManager.Web.DTOs.AccessControl;

namespace FaceIdManager.Web.Services;

public class AccessControlApiClient
{
    private readonly HttpClient _httpClient;

    public AccessControlApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<DoorStatusResponse>> GetDoorStatesAsync(
        CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetFromJsonAsync<List<DoorStatusResponse>>(
            "api/access-controller/states",
            cancellationToken);

        return response ?? [];
    }
}

