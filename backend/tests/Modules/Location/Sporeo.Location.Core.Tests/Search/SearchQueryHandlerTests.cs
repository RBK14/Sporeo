using FluentAssertions;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Location.Core.Common;
using Sporeo.Location.Core.Search.Abstractions;
using Sporeo.Location.Core.Search.Model;
using Sporeo.Location.Core.Search.Queries.AutocompleteLocations;
using Sporeo.Location.Core.Search.Queries.GetLocationDetails;

namespace Sporeo.Location.Core.Tests.Search;

public sealed class SearchQueryHandlerTests
{
    [Fact]
    public async Task AutocompleteHandler_ShouldPassTrimmedInputSessionAndLanguageToSearchService()
    {
        var suggestion = new PlaceSuggestion("place-1", "Kraków, Polska", "Kraków", "Polska");
        var searchService = new FakeSearchService
        {
            AutocompleteResult = Result.Success<IReadOnlyList<PlaceSuggestion>>([suggestion])
        };
        var sut = new AutocompleteLocationsQueryHandler(searchService);

        var result = await sut.Handle(new AutocompleteLocationsQuery("  Krak ", "token-1", "pl"), CancellationToken.None);

        result.Value.Should().ContainSingle().Which.Should().Be(suggestion);
        searchService.Calls.Should().ContainSingle().Which.Should().Be(("autocomplete", "Krak", "token-1", "pl"));
    }

    [Fact]
    public async Task AutocompleteHandler_WhenSearchServiceFails_ShouldReturnItsError()
    {
        var searchService = new FakeSearchService
        {
            AutocompleteResult = Result.Failure<IReadOnlyList<PlaceSuggestion>>(Errors.Search.ProviderUnavailable)
        };
        var sut = new AutocompleteLocationsQueryHandler(searchService);

        var result = await sut.Handle(new AutocompleteLocationsQuery("Krak", "token-1", null), CancellationToken.None);

        result.Error.Should().Be(Errors.Search.ProviderUnavailable);
    }

    [Fact]
    public async Task DetailsHandler_ShouldReturnPlaceWithCoordinates()
    {
        var details = new PlaceDetails("place-1", "Kraków, Polska", Coordinates.Create(50.0647, 19.945).Value);
        var searchService = new FakeSearchService { DetailsResult = details };
        var sut = new GetLocationDetailsQueryHandler(searchService);

        var result = await sut.Handle(new GetLocationDetailsQuery("place-1", "token-1", "en"), CancellationToken.None);

        result.Value.Should().Be(details);
        searchService.Calls.Should().ContainSingle().Which.Should().Be(("details", "place-1", "token-1", "en"));
    }

    [Fact]
    public async Task DetailsHandler_WhenPlaceIsNotFound_ShouldReturnPlaceNotFound()
    {
        var searchService = new FakeSearchService
        {
            DetailsResult = Result.Failure<PlaceDetails>(Errors.Search.PlaceNotFound)
        };
        var sut = new GetLocationDetailsQueryHandler(searchService);

        var result = await sut.Handle(new GetLocationDetailsQuery("place-1", "token-1", null), CancellationToken.None);

        result.Error.Should().Be(Errors.Search.PlaceNotFound);
    }

    private sealed class FakeSearchService : ISearchService
    {
        public Result<IReadOnlyList<PlaceSuggestion>> AutocompleteResult { get; init; } =
            Result.Success<IReadOnlyList<PlaceSuggestion>>([]);

        public Result<PlaceDetails> DetailsResult { get; init; } = Result.Failure<PlaceDetails>(Errors.Search.PlaceNotFound);

        public List<(string Operation, string Value, string SessionToken, string? LanguageCode)> Calls { get; } = [];

        public Task<Result<IReadOnlyList<PlaceSuggestion>>> AutocompleteAsync(
            string input,
            string sessionToken,
            string? languageCode,
            CancellationToken cancellationToken = default)
        {
            Calls.Add(("autocomplete", input, sessionToken, languageCode));
            return Task.FromResult(AutocompleteResult);
        }

        public Task<Result<PlaceDetails>> GetPlaceDetailsAsync(
            string placeId,
            string sessionToken,
            string? languageCode,
            CancellationToken cancellationToken = default)
        {
            Calls.Add(("details", placeId, sessionToken, languageCode));
            return Task.FromResult(DetailsResult);
        }
    }
}
