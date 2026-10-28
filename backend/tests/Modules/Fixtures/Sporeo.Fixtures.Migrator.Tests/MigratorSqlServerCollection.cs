namespace Sporeo.Fixtures.Migrator.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class MigratorSqlServerCollection : ICollectionFixture<object>
{
    public const string Name = "FixturesMigratorSqlServerLocalDb";
}
