using System.ComponentModel.DataAnnotations;

namespace Sporeo.Identity.Api.Configuration;

/// <summary>
/// Per-client limits of the endpoints that accept requests without a token.
/// </summary>
public sealed class IdentityRateLimitOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Identity:RateLimiting";

    /// <summary>
    /// Gets the limit of token requests. Slows down password guessing across many accounts from one address;
    /// the lockout already protects each account on its own.
    /// </summary>
    [Required]
    public SlidingWindowLimit Token { get; init; } = new() { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) };
}

/// <summary>
/// A sliding window limit applied to each client separately.
/// </summary>
public sealed class SlidingWindowLimit
{
    /// <summary>
    /// Gets how many requests a client may send within <see cref="Window"/>.
    /// </summary>
    [Range(1, 10_000)]
    public int PermitLimit { get; init; }

    /// <summary>
    /// Gets the length of the sliding window.
    /// </summary>
    public TimeSpan Window { get; init; }

    /// <summary>
    /// Gets how many segments the window is divided into; more segments release permits more smoothly.
    /// </summary>
    [Range(1, 100)]
    public int SegmentsPerWindow { get; init; } = 5;
}
