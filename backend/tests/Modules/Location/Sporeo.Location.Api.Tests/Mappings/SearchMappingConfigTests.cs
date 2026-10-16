using FluentAssertions;
using Mapster;
using Sporeo.Location.Contracts.Search.Requests;
using Sporeo.Location.Contracts.Search.Responses;
using Sporeo.Location.Core.Model;
using Sporeo.Location.Core.Search.Queries.AutocompleteLocations;

namespace Sporeo.Location.Api.Tests.Mappings;

public sealed class SearchMappingConfigTests
{
    private static readonly TypeAdapterConfig Config = CreateConfig();

    private static TypeAdapterConfig CreateConfig()
    {
        var config = new TypeAdapterConfig();
        config.Scan(typeof(DependencyInjection).Assembly);
        return config;
    }

    [Fact]
    public void Config_ShouldBeValid()
    {
        var act = () => Config.Compile();

        act.Should().NotThrow();
    }

    [Fact]
    public void AutocompleteLocationsRequest_ShouldMapToQuery()
    {
        var query = new AutocompleteLocationsRequest("Krak", "token-1", "en").Adapt<AutocompleteLocationsQuery>(Config);

        query.Should().Be(new AutocompleteLocationsQuery("Krak", "token-1", "en"));
    }

    [Fact]
    public void AutocompleteLocationsRequest_WithMissingValues_ShouldMapToEmptyStrings()
    {
        var query = new AutocompleteLocationsRequest(null, null).Adapt<AutocompleteLocationsQuery>(Config);

        query.Should().Be(new AutocompleteLocationsQuery(string.Empty, string.Empty, null));
    }

    [Fact]
    public void PlaceSuggestions_ShouldMapToResponses()
    {
        IReadOnlyList<PlaceSuggestion> suggestions = [new PlaceSuggestion("place-1", "Kraków, Polska", "Kraków", "Polska")];

        var response = suggestions.Adapt<IReadOnlyList<LocationSuggestionResponse>>(Config);

        response.Should().ContainSingle().Which.Should().Be(
            new LocationSuggestionResponse("place-1", "Kraków, Polska", "Kraków", "Polska"));
    }

    [Fact]
    public void PlaceDetails_ShouldMapToFlatResponseWithCoordinates()
    {
        var details = new PlaceDetails("place-1", "Kraków, Polska", Coordinates.Create(50.0647, 19.945).Value);

        var response = details.Adapt<LocationDetailsResponse>(Config);

        response.Should().Be(new LocationDetailsResponse("place-1", "Kraków, Polska", 50.0647, 19.945));
    }
}
