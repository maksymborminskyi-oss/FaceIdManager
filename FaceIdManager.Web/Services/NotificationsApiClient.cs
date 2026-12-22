using System.Net.Http.Json;
using FaceIdManager.Web.DTOs.Notifications;

namespace FaceIdManager.Web.Services;

public class NotificationsApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthorizedApiClient _authorizedApi;

    public NotificationsApiClient(
        HttpClient httpClient,
        AuthorizedApiClient authorizedApi)
    {
        _httpClient = httpClient;
        _authorizedApi = authorizedApi;
    }

    public async Task<List<NotificationResponse>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get, "api/notifications");

        using var response = await _authorizedApi.SendAsync(
            _httpClient, request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var details = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException(
                $"Ошибка получения уведомлений: {(int)response.StatusCode}. {details}",
                null, response.StatusCode);
        }

        return await response.Content.ReadFromJsonAsync<List<NotificationResponse>>(
            cancellationToken: cancellationToken) ?? [];
    }

    public async Task<int> GetUnreadCountAsync(
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get, "api/notifications/unread-count");

        using var response = await _authorizedApi.SendAsync(
            _httpClient, request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var details = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException(
                $"Ошибка получения количества уведомлений: {(int)response.StatusCode}. {details}",
                null, response.StatusCode);
        }

        return await response.Content.ReadFromJsonAsync<int>(
            cancellationToken: cancellationToken);
    }

    public async Task MarkAsReadAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Patch, $"api/notifications/{id}/read");

        using var response = await _authorizedApi.SendAsync(
            _httpClient, request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var details = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException(
                $"Ошибка изменения уведомления: {(int)response.StatusCode}. {details}",
                null, response.StatusCode);
        }
    }

    public async Task MarkAllAsReadAsync(
        CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Patch, "api/notifications/read-all");

        using var response = await _authorizedApi.SendAsync(
            _httpClient, request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var details = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException(
                $"Ошибка изменения уведомлений: {(int)response.StatusCode}. {details}",
                null, response.StatusCode);
        }
    }
}
