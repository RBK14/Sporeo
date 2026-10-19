namespace Sporeo.Identity.Api.Tests.Infrastructure;

/// <summary>
/// Shares one migrated LocalDB database between the token tests and runs them one at a time.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class IdentitySqlServerCollection : ICollectionFixture<IdentityTokenApiFactory>
{
    public const string Name = "IdentitySqlServerLocalDb";
}
