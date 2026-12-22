using System.Net.Http.Json;
using FaceIdManager.Web.DTOs.Departments;

namespace FaceIdManager.Web.Services;

public class DepartmentsApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthorizedApiClient _authorizedApi;

    public DepartmentsApiClient(
        HttpClient httpClient,
        AuthorizedApiClient authorizedApi)
    {
        _httpClient = httpClient;
        _authorizedApi = authorizedApi;
    }

    public Task<List<DepartmentResponse>> GetDepartmentsAsync(
        CancellationToken cancellationToken = default)
    {
        return GetAsync<List<DepartmentResponse>>(
            "api/departments", cancellationToken);
    }

    public Task<DepartmentResponse> GetDepartmentAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        return GetAsync<DepartmentResponse>(
            $"api/departments/{id}", cancellationToken);
    }

    public async Task<DepartmentResponse> CreateDepartmentAsync(
        CreateDepartmentRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Post, "api/departments", request, cancellationToken);

        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<DepartmentResponse>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException(
                "API returned an empty department response.");
    }

    public async Task UpdateDepartmentAsync(
        long id,
        UpdateDepartmentRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Put, $"api/departments/{id}", request, cancellationToken);

        await EnsureSuccessAsync(response);
    }

    public async Task DeleteDepartmentAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Delete, $"api/departments/{id}", null, cancellationToken);

        await EnsureSuccessAsync(response);
    }

    public async Task<int> TransferUsersAsync(
        long sourceDepartmentId,
        TransferUsersRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Put,
            $"api/departments/{sourceDepartmentId}/transfer-users",
            request,
            cancellationToken);

        await EnsureSuccessAsync(response);

        var result = await response.Content.ReadFromJsonAsync<TransferUsersResponse>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException(
                "API returned an empty transfer response.");

        return result.TransferredUsersCount;
    }

    public async Task<int> TransferAndDeleteDepartmentAsync(
        long sourceDepartmentId,
        TransferUsersRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(
            HttpMethod.Put,
            $"api/departments/{sourceDepartmentId}/transfer-and-delete",
            request,
            cancellationToken);

        await EnsureSuccessAsync(response);

        var result = await response.Content.ReadFromJsonAsync<TransferUsersResponse>(
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException(
                "API returned an empty transfer response.");

        return result.TransferredUsersCount;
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

    private class TransferUsersResponse
    {
        public int TransferredUsersCount { get; set; }
    }
}