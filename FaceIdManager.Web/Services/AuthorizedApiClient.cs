using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components.Authorization;

namespace FaceIdManager.Web.Services;

public class AuthorizedApiClient
{
    private readonly AuthenticationStateProvider _authenticationStateProvider;

    public AuthorizedApiClient(
        AuthenticationStateProvider authenticationStateProvider)
    {
        _authenticationStateProvider = authenticationStateProvider;
    }

    public async Task<HttpResponseMessage> SendAsync(
        HttpClient httpClient,
        HttpRequestMessage request,
        CancellationToken cancellationToken = default)
    {
        var authenticationState =
            await _authenticationStateProvider.GetAuthenticationStateAsync();

        var token = authenticationState.User
            .FindFirst("access_token")?.Value;

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new UnauthorizedAccessException(
                "JWT-токен пользователя отсутствует.");
        }

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await httpClient.SendAsync(
            request,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            await ApiErrorHandler.EnsureSuccessAsync(
                response,
                cancellationToken);
        }

        return response;
    }
}