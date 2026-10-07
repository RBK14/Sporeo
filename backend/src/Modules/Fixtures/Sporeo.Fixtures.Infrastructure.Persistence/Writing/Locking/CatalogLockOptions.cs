using System.ComponentModel.DataAnnotations;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Locking;

/// <summary>
/// Configurable settings for catalog locks taken by admin commands and fixture synchronization.
/// </summary>
public sealed class CatalogLockOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "CatalogLock";

    /// <summary>
    /// How long an admin command waits in total for all locks of one acquisition before giving up. Defaults to 5 seconds.
    /// </summary>
    [Range(100, 300_000)]
    public int AdminCommandTimeoutMilliseconds { get; set; } = 5_000;

    /// <summary>
    /// How long synchronization waits in total for all locks of one acquisition before giving up. Defaults to 30 seconds.
    /// </summary>
    [Range(100, 300_000)]
    public int SynchronizationTimeoutMilliseconds { get; set; } = 30_000;
}
