namespace Sporeo.Fixtures.Application.Common.ReadModels;

/// <summary>
/// External provider identity of a record that originated from synchronization.
/// </summary>
/// <param name="Name">The external provider name.</param>
/// <param name="Id">The identifier assigned by the external provider.</param>
public sealed record ExternalProviderReadModel(string Name, string Id)
{
    /// <summary>
    /// Creates a provider identity when both values are present.
    /// </summary>
    /// <param name="name">The external provider name, if any.</param>
    /// <param name="id">The identifier assigned by the external provider, if any.</param>
    /// <returns>The provider identity, or <see langword="null"/> for locally created records.</returns>
    public static ExternalProviderReadModel? From(string? name, string? id) =>
        name is null || id is null ? null : new ExternalProviderReadModel(name, id);
}
