using System.Net;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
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
            GetString(root, "error_description"));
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
    string? ErrorDescription)
{
    public JsonWebToken ReadAccessToken() => new JsonWebTokenHandler().ReadJsonWebToken(AccessToken!);

    public IReadOnlyList<string> Roles() =>
        ReadAccessToken().Claims.Where(claim => claim.Type == "role").Select(claim => claim.Value).ToArray();
}
