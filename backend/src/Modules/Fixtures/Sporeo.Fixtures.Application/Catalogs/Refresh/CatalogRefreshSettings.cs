namespace Sporeo.Fixtures.Application.Catalogs.Refresh;

/// <summary>
/// Settings of the catalog refresh.
/// </summary>
/// <param name="ManualCooldown">
/// How long after a call to the provider, failed or not, a <see cref="CatalogRefreshMode.Manual"/> request is skipped.
/// </param>
public sealed record CatalogRefreshSettings(TimeSpan ManualCooldown)
{
    /// <summary>
    /// The settings used unless a host registers its own.
    /// </summary>
    public static CatalogRefreshSettings Default { get; } = new(TimeSpan.FromMinutes(5));
}
