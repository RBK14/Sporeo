// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Sporeo.BuildingBlocks.Api.Proxies;

/// <summary>
/// The client address and scheme of requests that arrive through trusted reverse proxies.
/// </summary>
public static class ForwardedHeadersExtensions
{
    /// <summary>
    /// Configures the forwarded headers middleware to accept <c>X-Forwarded-For</c> and <c>X-Forwarded-Proto</c> only
    /// from the proxies of the validated <see cref="TrustedProxyOptions"/>. Headers from any other sender are ignored.
    /// </summary>
    /// <remarks>
    /// The host still calls <c>app.UseForwardedHeaders()</c>, first in the pipeline: before the rate limiter, which
    /// partitions by <c>RemoteIpAddress</c>, and before authentication, where OpenIddict checks for HTTPS.
    /// </remarks>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration holding the <c>ForwardedHeaders</c> section.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddBuildingBlocksForwardedHeaders(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<TrustedProxyOptions>()
            .Bind(configuration.GetSection(TrustedProxyOptions.SectionName))
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<TrustedProxyOptions>, TrustedProxyOptionsValidator>());

        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IConfigureOptions<ForwardedHeadersOptions>, ConfigureForwardedHeadersOptions>());

        return services;
    }
}
