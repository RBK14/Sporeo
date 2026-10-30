using System.Data;
using Dapper;

namespace Sporeo.BuildingBlocks.Infrastructure.Persistence.Dapper;

/// <summary>
/// Dapper type handler that writes a <see cref="DateTimeOffset"/> in UTC and reads one from a UTC
/// <see cref="DateTime"/>, the Dapper counterpart of the EF Core <c>UtcDateTimeOffsetConverter</c>.
/// </summary>
/// <remarks>
/// Npgsql accepts a <see cref="DateTimeOffset"/> parameter for <c>timestamp with time zone</c> only with an offset of
/// zero, and reads such a column as a <see cref="DateTime"/> of kind <see cref="DateTimeKind.Utc"/>, which Dapper would
/// not convert to a <see cref="DateTimeOffset"/> on its own. Register it with
/// <see cref="UtcDateTimeOffsetTypeHandlerRegistration.Register"/>.
/// </remarks>
public sealed class UtcDateTimeOffsetTypeHandler : SqlMapper.TypeHandler<DateTimeOffset>
{
    /// <inheritdoc />
    public override void SetValue(IDbDataParameter parameter, DateTimeOffset value)
    {
        ArgumentNullException.ThrowIfNull(parameter);

        parameter.DbType = DbType.DateTimeOffset;
        parameter.Value = value.ToUniversalTime();
    }

    /// <inheritdoc />
    public override DateTimeOffset Parse(object value) => value switch
    {
        DateTimeOffset dateTimeOffset => dateTimeOffset.ToUniversalTime(),

        // A local time is converted to its instant; an unspecified one comes from a column without a time zone,
        // whose values the services always write in UTC.
        DateTime { Kind: DateTimeKind.Local } local => new DateTimeOffset(local).ToUniversalTime(),
        DateTime dateTime => new DateTimeOffset(DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)),
        _ => throw new DataException($"Cannot convert {value.GetType().Name} to {nameof(DateTimeOffset)}.")
    };
}

/// <summary>
/// Registers <see cref="UtcDateTimeOffsetTypeHandler"/> with Dapper.
/// </summary>
public static class UtcDateTimeOffsetTypeHandlerRegistration
{
    private static int _registered;

    /// <summary>
    /// Registers <see cref="UtcDateTimeOffsetTypeHandler"/> for <see cref="DateTimeOffset"/> and
    /// <see cref="Nullable{DateTimeOffset}"/> if it is not already registered. Dapper handlers are process-wide, so a
    /// read store registers it once, for example from its static constructor or its module registration.
    /// </summary>
    /// <remarks>
    /// Dapper looks a parameter type up in its built-in type map before its handlers, and
    /// <see cref="SqlMapper.AddTypeHandler{T}(SqlMapper.TypeHandler{T})"/> leaves the map as it is, so without removing
    /// <see cref="DateTimeOffset"/> and its nullable form from the map first the handler would only ever read values,
    /// and a parameter with a local offset would still reach Npgsql and fail.
    /// </remarks>
    public static void Register()
    {
        if (Interlocked.Exchange(ref _registered, 1) == 1)
        {
            return;
        }

        SqlMapper.RemoveTypeMap(typeof(DateTimeOffset));
        SqlMapper.RemoveTypeMap(typeof(DateTimeOffset?));
        SqlMapper.AddTypeHandler(new UtcDateTimeOffsetTypeHandler());
    }
}
