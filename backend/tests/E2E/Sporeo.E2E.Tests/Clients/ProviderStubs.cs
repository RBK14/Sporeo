// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Sporeo.E2E.Tests.Clients;

/// <summary>
/// The WireMock stubs of the external providers, through their admin API: a test adds the answers it needs on top of
/// the recorded ones (backend/tests/E2E/Stubs) and reads the journal of the requests the system sent.
/// </summary>
/// <remarks>
/// The mappings a test adds take precedence over the recorded ones (priority 1 against 5 and 10) and are removed after
/// the test (<see cref="RemoveAddedMappingsAsync"/>); the recorded mappings are never changed.
/// </remarks>
public sealed class ProviderStubs : IDisposable
{
    private const int TestPriority = 1;

    private readonly HttpClient _http;
    private readonly List<Guid> _addedMappings = [];

    public ProviderStubs(Uri baseAddress)
    {
        _http = new HttpClient { BaseAddress = baseAddress };
    }

    /// <summary>
    /// The path pattern of a TheSportsDB endpoint (e.g. <c>all_leagues.php</c>) under the stubs, whatever the key.
    /// </summary>
    public static string TheSportsDb(string endpoint) => $"/thesportsdb/api/v1/json/[^/]+/{Regex.Escape(endpoint)}";

    /// <summary>A concrete URL of a TheSportsDB endpoint under the stubs, to send a request to it.</summary>
    public static string TheSportsDbUrl(string endpoint) => $"/thesportsdb/api/v1/json/e2e-key/{endpoint}";

    /// <summary>
    /// A GET request to a path matching the pattern, optionally with query parameters matching the given matchers.
    /// </summary>
    public static JsonObject Get(string urlPathPattern, params (string Name, JsonObject Matcher)[] query)
    {
        var request = new JsonObject
        {
            ["method"] = "GET",
            ["urlPathPattern"] = urlPathPattern
        };

        if (query.Length > 0)
        {
            var parameters = new JsonObject();
            foreach (var (name, matcher) in query)
                parameters[name] = matcher;
            request["queryParameters"] = parameters;
        }

        return request;
    }

    /// <summary>A matcher for a value containing the text, whatever its case.</summary>
    public static JsonObject Containing(string text) => new() { ["matches"] = $"(?i).*{Regex.Escape(text)}.*" };

    /// <summary>A matcher for a value equal to the text.</summary>
    public static JsonObject EqualTo(string text) => new() { ["equalTo"] = text };

    /// <summary>
    /// Answers the matching requests with the JSON body until the end of the test, after the delay if one is given.
    /// </summary>
    /// <returns>The id of the mapping, to remove it before the end of the test.</returns>
    public Task<Guid> RespondAsync(JsonObject request, JsonNode body, TimeSpan? delay = null)
    {
        var response = Json(body);

        if (delay is { } value)
            response["fixedDelayMilliseconds"] = (int)value.TotalMilliseconds;

        return AddMappingAsync(request, response);
    }

    /// <summary>
    /// Answers the matching requests with the status and no body, until the end of the test. A
    /// <paramref name="retryAfter"/> adds the Retry-After header a rate limit (429) carries.
    /// </summary>
    /// <returns>The id of the mapping, to remove it before the end of the test.</returns>
    public Task<Guid> FailAsync(JsonObject request, int status, TimeSpan? retryAfter = null) =>
        AddMappingAsync(request, Failure(status, retryAfter));

    /// <summary>
    /// Answers the first matching request with the status and every later one with the JSON body: a provider that
    /// recovers, e.g. after a short rate limit.
    /// </summary>
    public async Task FailOnceThenRespondAsync(JsonObject request, int status, JsonNode body, TimeSpan? retryAfter = null)
    {
        var scenario = $"recovers-{Guid.NewGuid():N}";
        await AddMappingAsync(request, Failure(status, retryAfter), scenario, requiredState: "Started", newState: "Recovered");
        await AddMappingAsync(request, Json(body), scenario, requiredState: "Recovered");
    }

    /// <summary>
    /// The URLs (path and query) of the requests matching the pattern since the start of the test.
    /// </summary>
    public async Task<IReadOnlyList<string>> FindRequestsAsync(JsonObject request)
    {
        using var response = await _http.PostAsJsonAsync("__admin/requests/find", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonNode>();
        return body?["requests"]?.AsArray().Select(entry => entry!["url"]!.GetValue<string>()).ToList() ?? [];
    }

    /// <summary>
    /// Sends a request to the stubs as the system would and returns the answer, e.g. to extend a recorded response.
    /// The request stays in the journal.
    /// </summary>
    public async Task<JsonNode> GetJsonAsync(string path) =>
        await _http.GetFromJsonAsync<JsonNode>(path.TrimStart('/'))
        ?? throw new InvalidOperationException($"The stubs answered {path} with no body.");

    /// <summary>
    /// The number of requests matching the pattern since the start of the test (or the last
    /// <see cref="ClearJournalAsync"/>).
    /// </summary>
    public async Task<int> CountRequestsAsync(JsonObject request)
    {
        using var response = await _http.PostAsJsonAsync("__admin/requests/count", request);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<JsonNode>();
        return body?["count"]?.GetValue<int>() ?? 0;
    }

    /// <summary>Empties the request journal; called before every test.</summary>
    public async Task ClearJournalAsync()
    {
        using var response = await _http.DeleteAsync("__admin/requests");
        response.EnsureSuccessStatusCode();
    }

    /// <summary>Removes one mapping the test added, before the end of the test.</summary>
    public async Task RemoveMappingAsync(Guid id)
    {
        using var response = await _http.DeleteAsync($"__admin/mappings/{id}");
        response.EnsureSuccessStatusCode();
        _addedMappings.Remove(id);
    }

    /// <summary>Removes the mappings the test added; called after every test.</summary>
    public async Task RemoveAddedMappingsAsync()
    {
        foreach (var id in _addedMappings)
        {
            using var response = await _http.DeleteAsync($"__admin/mappings/{id}");
        }

        _addedMappings.Clear();
    }

    private static JsonObject Json(JsonNode body) => new()
    {
        ["status"] = 200,
        ["headers"] = new JsonObject { ["Content-Type"] = "application/json" },
        // A copy, as the caller may reuse the body and a node has one parent.
        ["jsonBody"] = body.DeepClone()
    };

    private static JsonObject Failure(int status, TimeSpan? retryAfter)
    {
        var response = new JsonObject { ["status"] = status };
        if (retryAfter is { } value)
            response["headers"] = new JsonObject { ["Retry-After"] = ((int)value.TotalSeconds).ToString() };
        return response;
    }

    private async Task<Guid> AddMappingAsync(
        JsonObject request,
        JsonObject response,
        string? scenario = null,
        string? requiredState = null,
        string? newState = null)
    {
        var id = Guid.NewGuid();
        var mapping = new JsonObject
        {
            ["id"] = id.ToString(),
            ["priority"] = TestPriority,
            // A copy: the caller may still use the pattern, e.g. to count the requests, and a node has one parent.
            ["request"] = request.DeepClone(),
            ["response"] = response
        };

        if (scenario is not null)
        {
            mapping["scenarioName"] = scenario;
            mapping["requiredScenarioState"] = requiredState;
            if (newState is not null)
                mapping["newScenarioState"] = newState;
        }

        using var answer = await _http.PostAsJsonAsync("__admin/mappings", mapping);

        if (!answer.IsSuccessStatusCode)
            throw new InvalidOperationException(
                $"The stubs refused the mapping: {(int)answer.StatusCode} {await answer.Content.ReadAsStringAsync()}");

        _addedMappings.Add(id);
        return id;
    }

    public void Dispose() => _http.Dispose();
}
