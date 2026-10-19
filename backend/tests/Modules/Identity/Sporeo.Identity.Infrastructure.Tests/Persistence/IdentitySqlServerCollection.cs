namespace Sporeo.Identity.Infrastructure.Tests.Persistence;

/// <summary>
/// Runs the tests that need SQL Server LocalDB one at a time.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class IdentitySqlServerCollection
{
    public const string Name = "IdentityInfrastructureSqlServerLocalDb";
}
