namespace Sporeo.Fixtures.Contracts.Common;

/// <summary>
/// External provider identity of a record that originated from synchronization.
/// </summary>
/// <param name="Name">The external provider name.</param>
/// <param name="Id">The identifier assigned by the external provider.</param>
public sealed record ExternalProviderResponse(string Name, string Id);
