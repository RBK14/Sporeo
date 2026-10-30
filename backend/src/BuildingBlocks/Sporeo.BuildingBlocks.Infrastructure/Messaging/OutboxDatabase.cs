namespace Sporeo.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// The database engine that holds the outbox and inbox tables of a service. It decides the row lock statements the
/// outbox uses, which differ per engine, so each service states it explicitly instead of the outbox assuming one.
/// </summary>
public enum OutboxDatabase
{
    /// <summary>
    /// Microsoft SQL Server, locking rows with table hints.
    /// </summary>
    SqlServer,

    /// <summary>
    /// PostgreSQL, locking rows with <c>FOR UPDATE</c>.
    /// </summary>
    Postgres
}
