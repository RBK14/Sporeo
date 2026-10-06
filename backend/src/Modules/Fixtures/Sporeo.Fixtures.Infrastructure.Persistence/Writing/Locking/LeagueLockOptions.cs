using System.ComponentModel.DataAnnotations;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Locking;

/// <summary>
/// Configurable settings for league locks taken by deletions and fixture synchronization.
/// </summary>
public sealed class LeagueLockOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "LeagueLock";

    /// <summary>
    /// How long to wait for a league lock before giving up. Defaults to 30 seconds.
    /// </summary>
    [Range(100, 300_000)]
    public int TimeoutMilliseconds { get; set; } = 30_000;
}
