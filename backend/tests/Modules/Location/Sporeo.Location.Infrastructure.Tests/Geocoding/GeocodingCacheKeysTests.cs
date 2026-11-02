using FluentAssertions;
using Sporeo.Location.Infrastructure.Caching;

namespace Sporeo.Location.Infrastructure.Tests.Geocoding;

public sealed class GeocodingCacheKeysTests
{
    [Fact]
    public void VenueKey_ShouldPrefixNormalizedAddressWithLocationVenues()
    {
        GeocodingCacheKeys.VenueKey("national stadium, warsaw, poland")
            .Should().Be("location:venues:v2:national stadium, warsaw, poland");
    }

    [Fact]
    public void CreateKey_ShouldNormalizeVenueAddress()
    {
        GeocodingCache.CreateKey("  The National   Stadium ", null, "WARSAW", " Poland")
            .Should().Be("location:venues:v2:national stadium, warsaw, poland");
    }
}
