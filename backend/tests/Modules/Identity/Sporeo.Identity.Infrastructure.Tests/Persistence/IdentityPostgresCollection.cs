namespace Sporeo.Identity.Infrastructure.Tests.Persistence;

/// <summary>
/// Runs the tests that need PostgreSQL one at a time.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class IdentityPostgresCollection
{
    public const string Name = "IdentityInfrastructurePostgres";
}
