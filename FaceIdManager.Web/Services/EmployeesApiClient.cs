using System.Net.Http.Json;
using FaceIdManager.Web.DTOs.Common;
using FaceIdManager.Web.DTOs.Employees;

namespace FaceIdManager.Web.Services;

public class EmployeesApiClient
{
    private readonly HttpClient _httpClient;

    public EmployeesApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<PagedResponse<EmployeeResponse>> GetEmployeesAsync(
        string? search = null,
        bool? isActive = null,
        long? departmentId = null,
        long? positionId = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var parameters = new List<string>
        {
            $"page={page}",
            $"pageSize={pageSize}"
        };

        if (!string.IsNullOrWhiteSpace(search))
        {
            parameters.Add(
                $"search={Uri.EscapeDataString(search.Trim())}");
        }

        if (isActive.HasValue)
        {
            parameters.Add($"isActive={isActive.Value.ToString().ToLowerInvariant()}");
        }

        if (departmentId.HasValue)
        {
            parameters.Add($"departmentId={departmentId.Value}");
        }

        if (positionId.HasValue)
        {
            parameters.Add($"positionId={positionId.Value}");
        }

        var url = $"api/users?{string.Join("&", parameters)}";

        return await GetAsync<PagedResponse<EmployeeResponse>>(
            url,
            cancellationToken);
    }

    public async Task<List<DepartmentOption>> GetDepartmentsAsync(
        CancellationToken cancellationToken = default)
    {
        return await GetAsync<List<DepartmentOption>>(
            "api/departments",
            cancellationToken);
    }

    public async Task<List<PositionOption>> GetPositionsAsync(
        CancellationToken cancellationToken = default)
    {
        return await GetAsync<List<PositionOption>>(
            "api/positions",
            cancellationToken);
    }

    public async Task CreateEmployeeAsync(
        CreateEmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        await SendAsync(
            HttpMethod.Post,
            "api/users",
            request,
            cancellationToken);
    }

    public async Task UpdateEmployeeAsync(
        long id,
        UpdateEmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        await SendAsync(
            HttpMethod.Put,
            $"api/users/{id}",
            request,
            cancellationToken);
    }

    public async Task DeleteEmployeeAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        await SendAsync(
            HttpMethod.Delete,
            $"api/users/{id}",
            null,
            cancellationToken);
    }

    private async Task<T> GetAsync<T>(
        string url,
        CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync(
            url,
            cancellationToken);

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
        {
            request.Content = JsonContent.Create(content);
        }

        using var response = await _httpClient.SendAsync(
            request,
            cancellationToken);

        await EnsureSuccessAsync(response);
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var errorContent = await response.Content.ReadAsStringAsync();

        throw new HttpRequestException(
            $"API request failed. " +
            $"Status: {(int)response.StatusCode} ({response.StatusCode}). " +
            $"Details: {errorContent}",
            null,
            response.StatusCode);
    }
}
