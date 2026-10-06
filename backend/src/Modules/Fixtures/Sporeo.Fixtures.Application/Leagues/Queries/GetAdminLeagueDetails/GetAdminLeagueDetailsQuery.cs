using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagueDetails;

/// <summary>
/// Query that retrieves the full administrative view of a league, including soft-deleted leagues.
/// </summary>
/// <param name="LeagueId">The identifier of the league to retrieve.</param>
public sealed record GetAdminLeagueDetailsQuery(LeagueId LeagueId) : IQuery<AdminLeagueDetailsReadModel>;
