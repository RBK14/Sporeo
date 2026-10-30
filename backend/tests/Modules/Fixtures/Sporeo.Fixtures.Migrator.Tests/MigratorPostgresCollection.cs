namespace Sporeo.Fixtures.Migrator.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class MigratorPostgresCollection : ICollectionFixture<object>
{
    public const string Name = "FixturesMigratorPostgres";
}
