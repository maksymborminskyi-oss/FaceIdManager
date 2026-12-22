using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components.Authorization;
using FaceIdManager.Web.DTOs.Accounts;

namespace FaceIdManager.Web.Services;

public class AccountsApiClient
{
    private readonly HttpClient _httpClient;
    private readonly AuthenticationStateProvider _authenticationStateProvider;

    public AccountsApiClient(
        HttpClient httpClient,
        AuthenticationStateProvider authenticationStateProvider)
    {
        _httpClient = httpClient;
        _authenticationStateProvider = authenticationStateProvider;
    }

    private async Task<HttpRequestMessage> CreateAuthorizedRequestAsync(
        HttpMethod method,
        string url)
    {
        var authenticationState =
            await _authenticationStateProvider.GetAuthenticationStateAsync();

        var token = authenticationState.User
            .FindFirst("access_token")?.Value;

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new UnauthorizedAccessException(
                "Пользователь не авторизован.");
        }

        var request = new HttpRequestMessage(method, url);

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return request;
    }

    public async Task<AccountResponse?> GetMyAccountAsync()
    {
        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            "api/accounts/me");

        using var response = await _httpClient.SendAsync(request);

        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<AccountResponse>();
    }

    public async Task ChangeMyPasswordAsync(
        ChangeMyPasswordRequest request)
    {
        using var httpRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Put,
            "api/accounts/me/password");

        httpRequest.Content = JsonContent.Create(request);

        using var response = await _httpClient.SendAsync(httpRequest);

        await EnsureSuccessAsync(response);
    }

    public async Task<List<AccountResponse>> GetAccountsAsync()
    {
        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Get,
            "api/accounts");

        using var response = await _httpClient.SendAsync(request);

        await EnsureSuccessAsync(response);

        return await response.Content.ReadFromJsonAsync<List<AccountResponse>>()
            ?? [];
    }

    public async Task CreateAccountAsync(CreateAccountRequest request)
    {
        using var httpRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Post,
            "api/accounts");

        httpRequest.Content = JsonContent.Create(request);

        using var response = await _httpClient.SendAsync(httpRequest);

        await EnsureSuccessAsync(response);
    }

    public async Task UpdateAccountAsync(
        long id,
        UpdateAccountRequest request)
    {
        using var httpRequest = await CreateAuthorizedRequestAsync(
            HttpMethod.Put,
            $"api/accounts/{id}");

        httpRequest.Content = JsonContent.Create(request);

        using var response = await _httpClient.SendAsync(httpRequest);

        await EnsureSuccessAsync(response);
    }

    public async Task DeleteAccountAsync(long id)
    {
        using var request = await CreateAuthorizedRequestAsync(
            HttpMethod.Delete,
            $"api/accounts/{id}");

        using var response = await _httpClient.SendAsync(request);

        await EnsureSuccessAsync(response);
    }

    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return;

        var details = await response.Content.ReadAsStringAsync();

        throw new HttpRequestException(
            $"API вернул ошибку {(int)response.StatusCode} " +
            $"{response.StatusCode}: {details}",
            null,
            response.StatusCode);
    }
}