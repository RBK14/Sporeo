namespace Sporeo.Location.Infrastructure.Tests.Infrastructure;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class LocationPostgresCollection : ICollectionFixture<object>
{
    public const string Name = "LocationPostgres";
}
