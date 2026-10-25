using System.ComponentModel.DataAnnotations;

namespace Sporeo.BuildingBlocks.Api.RateLimiting;

/// <summary>
/// A sliding window limit applied to each client separately.
/// </summary>
public sealed class SlidingWindowLimit
{
    /// <summary>
    /// The highest <see cref="PermitLimit"/>.
    /// </summary>
    public const int MaxPermitLimit = 10_000;

    /// <summary>
    /// The highest <see cref="SegmentsPerWindow"/>.
    /// </summary>
    public const int MaxSegmentsPerWindow = 100;

    /// <summary>
    /// Gets what <see cref="IsValid"/> requires, for the message of a failed validation.
    /// </summary>
    public static string Requirements =>
        $"a PermitLimit of 1-{MaxPermitLimit}, a positive Window and 1-{MaxSegmentsPerWindow} SegmentsPerWindow";

    /// <summary>
    /// Gets how many requests a client may send within <see cref="Window"/>.
    /// </summary>
    [Range(1, MaxPermitLimit)]
    public int PermitLimit { get; init; }

    /// <summary>
    /// Gets the length of the sliding window.
    /// </summary>
    public TimeSpan Window { get; init; }

    /// <summary>
    /// Gets how many segments the window is divided into; more segments release permits more smoothly.
    /// </summary>
    [Range(1, MaxSegmentsPerWindow)]
    public int SegmentsPerWindow { get; init; } = 5;

    /// <summary>
    /// Gets the length of one segment: the oldest segment, and its permits, expire one segment later.
    /// </summary>
    public TimeSpan SegmentLength => Window / SegmentsPerWindow;

    /// <summary>
    /// Checks the ranges of the limit. A limit nested in an options class escapes <c>ValidateDataAnnotations</c>,
    /// so the options that hold one validate it with this method.
    /// </summary>
    /// <returns><see langword="true"/> when the limit meets the <see cref="Requirements"/>.</returns>
    public bool IsValid() =>
        PermitLimit is >= 1 and <= MaxPermitLimit &&
        SegmentsPerWindow is >= 1 and <= MaxSegmentsPerWindow &&
        Window > TimeSpan.Zero;
}
