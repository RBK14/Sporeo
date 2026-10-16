using Mapster;
using Sporeo.Location.Contracts.Search.Requests;
using Sporeo.Location.Contracts.Search.Responses;
using Sporeo.Location.Core.Model;
using Sporeo.Location.Core.Search.Queries.AutocompleteLocations;

namespace Sporeo.Location.Api.Mappings;

internal sealed class SearchMappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        // Missing parameters become empty strings so the query validator reports them as required.
        config.NewConfig<AutocompleteLocationsRequest, AutocompleteLocationsQuery>()
            .MapWith(src => new AutocompleteLocationsQuery(
                src.Input ?? string.Empty,
                src.SessionToken ?? string.Empty,
                src.LanguageCode));

        config.NewConfig<PlaceSuggestion, LocationSuggestionResponse>()
            .MapToConstructor(true);

        config.NewConfig<PlaceDetails, LocationDetailsResponse>()
            .MapWith(src => new LocationDetailsResponse(
                src.PlaceId,
                src.FormattedAddress,
                src.Coordinates.Latitude,
                src.Coordinates.Longitude));
    }
}
