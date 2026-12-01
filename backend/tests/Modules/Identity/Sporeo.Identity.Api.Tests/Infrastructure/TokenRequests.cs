// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Sporeo.Identity.Contracts.Accounts;
using Sporeo.Identity.Core.Sessions;

namespace Sporeo.Identity.Api.Tests.Infrastructure;

/// <summary>
/// Sends OAuth token requests the way the web and mobile apps do.
/// </summary>
internal static class TokenRequests
{
    public static Task<TokenResponse> PasswordAsync(
        HttpClient client,
        string username,
        string password,
        string? clientId = SignInClients.Web,
        string? scope = "offline_access")
    {
        var parameters = new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["username"] = username,
            ["password"] = password
        };
        AddOptional(parameters, "client_id", clientId);
        AddOptional(parameters, "scope", scope);

        return SendAsync(client, parameters);
    }

    public static Task<TokenResponse> RefreshAsync(
        HttpClient client,
        string refreshToken,
        string clientId = SignInClients.Web) =>
        SendAsync(client, new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken,
            ["client_id"] = clientId
        });

    /// <summary>
    /// Signs one device out by revoking its refresh token at <c>/connect/revoke</c>.
    /// </summary>
    public static async Task<HttpStatusCode> RevokeAsync(
        HttpClient client,
        string token,
        string clientId = SignInClients.Web,
        string tokenTypeHint = "refresh_token")
    {
        using var response = await client.PostAsync("/connect/revoke", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["token"] = token,
            ["token_type_hint"] = tokenTypeHint,
            ["client_id"] = clientId
        }));

        return response.StatusCode;
    }

    /// <summary>
    /// Signs the account of the access token out of every device.
    /// </summary>
    public static async Task<HttpStatusCode> RevokeAllSessionsAsync(HttpClient client, string? accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/me/sessions/revoke");
        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        using var response = await client.SendAsync(request);

        return response.StatusCode;
    }

    /// <summary>
    /// Deletes the account of the access token, confirmed with its password.
    /// </summary>
    public static Task<HttpResponseMessage> DeleteAccountAsync(HttpClient client, string? accessToken, string password)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/me/deletion")
        {
            Content = JsonContent.Create(new DeleteAccountRequest(password))
        };
        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return client.SendAsync(request);
    }

    public static async Task<TokenResponse> SendAsync(HttpClient client, Dictionary<string, string> parameters)
    {
        using var response = await client.PostAsync("/connect/token", new FormUrlEncodedContent(parameters));
        var body = await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;

        return new TokenResponse(
            response.StatusCode,
            GetString(root, "access_token"),
            GetString(root, "refresh_token"),
            GetString(root, "error"),
            GetString(root, "error_description"),
            GetString(root, "error_code"));
    }

    private static void AddOptional(Dictionary<string, string> parameters, string name, string? value)
    {
        if (value is not null)
        {
            parameters[name] = value;
        }
    }

    private static string? GetString(JsonElement root, string name) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty(name, out var value) ? value.GetString() : null;
}

internal sealed record TokenResponse(
    HttpStatusCode StatusCode,
    string? AccessToken,
    string? RefreshToken,
    string? Error,
    string? ErrorDescription,
    string? ErrorCode)
{
    public JsonWebToken ReadAccessToken() => new JsonWebTokenHandler().ReadJsonWebToken(AccessToken!);

    public IReadOnlyList<string> Roles() =>
        ReadAccessToken().Claims.Where(claim => claim.Type == "role").Select(claim => claim.Value).ToArray();
}
