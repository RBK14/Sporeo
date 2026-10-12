using Mapster;
using Sporeo.Fixtures.Application.Seasons.Commands.CreateSeason;
using Sporeo.Fixtures.Application.Seasons.Commands.DeleteSeason;
using Sporeo.Fixtures.Application.Seasons.Commands.SetCurrentSeason;
using Sporeo.Fixtures.Contracts.Seasons.Requests;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;

namespace Sporeo.Fixtures.Api.Mappings;

internal sealed class SeasonMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        // Callers must run AdminRequestValidation first: typed ids throw on Guid.Empty.
        config.NewConfig<DeleteSeasonRequest, DeleteSeasonCommand>()
            .MapWith(src => new DeleteSeasonCommand(SeasonId.FromValue(src.SeasonId)));

        config.NewConfig<SetCurrentSeasonRequest, SetCurrentSeasonCommand>()
            .MapWith(src => new SetCurrentSeasonCommand(SeasonId.FromValue(src.SeasonId)));

        config.NewConfig<CreateSeasonRequest, CreateSeasonCommand>()
            .MapWith(src => new CreateSeasonCommand(
                LeagueId.FromValue(src.LeagueId),
                src.Name));
    }
}
