namespace Sporeo.Location.Infrastructure.Tests.Infrastructure;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class LocationSqlServerCollection : ICollectionFixture<object>
{
    public const string Name = "LocationSqlServerLocalDb";
}
