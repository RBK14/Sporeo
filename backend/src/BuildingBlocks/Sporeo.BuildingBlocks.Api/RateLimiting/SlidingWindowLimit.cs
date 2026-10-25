using System.ComponentModel.DataAnnotations;

namespace Sporeo.BuildingBlocks.Api.RateLimiting;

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

    /// <summary>
    /// Gets the length of one segment: the oldest segment, and its permits, expire one segment later.
    /// </summary>
    public TimeSpan SegmentLength => Window / SegmentsPerWindow;

    /// <summary>
    /// Checks the ranges of the limit. A limit nested in an options class escapes <c>ValidateDataAnnotations</c>,
    /// so the options that hold one validate it with this method.
    /// </summary>
    /// <returns><see langword="true"/> when the limit has a PermitLimit of 1-10000, a positive Window and
    /// 1-100 SegmentsPerWindow.</returns>
    public bool IsValid() =>
        PermitLimit is >= 1 and <= 10_000 &&
        SegmentsPerWindow is >= 1 and <= 100 &&
        Window > TimeSpan.Zero;
}
