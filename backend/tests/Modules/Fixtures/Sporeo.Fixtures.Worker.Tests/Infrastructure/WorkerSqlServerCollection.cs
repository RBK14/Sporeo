namespace Sporeo.Fixtures.Worker.Tests.Infrastructure;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class WorkerSqlServerCollection : ICollectionFixture<object>
{
    public const string Name = "FixturesWorkerSqlServerLocalDb";
}
