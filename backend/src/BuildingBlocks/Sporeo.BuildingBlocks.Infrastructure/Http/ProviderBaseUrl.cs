// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.BuildingBlocks.Infrastructure.Http;

/// <summary>
/// The rule every external provider base URL must meet.
/// </summary>
public static class ProviderBaseUrl
{
    /// <summary>
    /// Returns <see langword="true"/> for an absolute HTTPS URL, or an absolute HTTP URL on a loopback host.
    /// </summary>
    /// <remarks>
    /// A provider is always reached over HTTPS, because its requests carry API keys. Plain HTTP is accepted only on a
    /// loopback host: there the stubs of the end-to-end environment answer in place of the providers, and no request
    /// leaves the machine.
    /// </remarks>
    /// <param name="baseUrl">The configured base URL.</param>
    public static bool IsAllowed(string? baseUrl) =>
        Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback));
}
