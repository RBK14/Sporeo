// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Location.Core.Search.Abstractions;
using Sporeo.Location.Core.Search.Model;
using Sporeo.Location.Core.Search.Queries.AutocompleteLocations;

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

    private sealed class FakeSearchService : ISearchService
    {
        public Result<IReadOnlyList<PlaceSuggestion>> AutocompleteResult { get; init; } =
            Result.Success<IReadOnlyList<PlaceSuggestion>>([]);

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
            throw new NotSupportedException();
        }
    }
}
