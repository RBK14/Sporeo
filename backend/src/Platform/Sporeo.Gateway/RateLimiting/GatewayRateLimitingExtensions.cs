// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Api.RateLimiting;
using Sporeo.Gateway.Errors;

namespace Sporeo.Gateway.RateLimiting;

/// <summary>
/// The global rate limit of the gateway: a coarse limit of all the traffic of one client, on top of the limits the
/// services keep for their own endpoints. The counters live in memory, which holds for a single gateway instance.
/// </summary>
internal static class GatewayRateLimitingExtensions
{
    /// <summary>
    /// Registers the limiter that partitions every request by its user, or by its address without a valid token.
    /// </summary>
    public static IServiceCollection AddGatewayRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<GatewayRateLimitOptions>()
            .Bind(configuration.GetSection(GatewayRateLimitOptions.SectionName))
            // A limit out of range stops the host instead of letting every request through or none.
            .Validate(
                o => o.Anonymous?.IsValid() == true,
                $"{GatewayRateLimitOptions.SectionName}:{nameof(GatewayRateLimitOptions.Anonymous)} requires " +
                $"{SlidingWindowLimit.Requirements}.")
            .Validate(
                o => o.Authenticated?.IsValid() == true,
                $"{GatewayRateLimitOptions.SectionName}:{nameof(GatewayRateLimitOptions.Authenticated)} requires " +
                $"{SlidingWindowLimit.Requirements}.")
            .ValidateOnStart();

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            // Global rather than a policy per route: unknown paths and the routes added later are limited too.
            limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(CreatePartition);
            limiter.OnRejected = WriteRejectionAsync;
        });

        return services;
    }

    // The probes of the orchestrator are never limited: with misconfigured forwarded headers all the traffic shares
    // one address, and a 429 there would restart the gateway.
    private static RateLimitPartition<string> CreatePartition(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/health") || context.Request.Path.StartsWithSegments("/alive"))
        {
            return RateLimitPartition.GetNoLimiter(string.Empty);
        }

        var (key, limit) = SelectLimit(context);

        return SlidingWindowRateLimiting.CreatePartition(key, limit);
    }

    // The limiter runs after the authentication, so a valid token names its user: users behind one address
    // (carrier-grade NAT) do not share a limit. An invalid token leaves the request anonymous, so guessing tokens
    // counts against the address, or the /64 network of an IPv6 client. Behind a trusted proxy RemoteIpAddress is the
    // client address of its headers.
    private static (string Key, SlidingWindowLimit Limit) SelectLimit(HttpContext context)
    {
        var options = context.RequestServices.GetRequiredService<IOptions<GatewayRateLimitOptions>>().Value;

        var subject = context.User.Identity?.IsAuthenticated == true
            ? context.User.FindFirstValue(SporeoClaimTypes.Subject)
            : null;

        return subject is not null
            ? ($"user:{subject}", options.Authenticated)
            : ($"ip:{ClientAddressKey.From(context.Connection.RemoteIpAddress)}", options.Anonymous);
    }

    // Like the other errors of the gateway, a ProblemDetails with the status alone; the services answer their own
    // limits with their error codes.
    private static async ValueTask WriteRejectionAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        SlidingWindowRateLimiting.SetRetryAfter(context, SelectLimit(context.HttpContext).Limit.SegmentLength);

        await GatewayProblems.WriteAsync(context.HttpContext, StatusCodes.Status429TooManyRequests);
    }
}
