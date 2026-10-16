using System.ComponentModel.DataAnnotations;

namespace Sporeo.Location.Api.Configuration;

/// <summary>
/// Per-client limits of the location search endpoints, which proxy a paid Google API.
/// </summary>
public sealed class SearchRateLimitOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Search:RateLimiting";

    /// <summary>
    /// Gets the limit of suggestion requests. Called on every keystroke, so it allows short bursts.
    /// </summary>
    [Required]
    public SlidingWindowLimit Autocomplete { get; init; } = new() { PermitLimit = 30, Window = TimeSpan.FromSeconds(10) };

    /// <summary>
    /// Gets the limit of details requests. Called once per selected suggestion.
    /// </summary>
    [Required]
    public SlidingWindowLimit Details { get; init; } = new() { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) };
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
