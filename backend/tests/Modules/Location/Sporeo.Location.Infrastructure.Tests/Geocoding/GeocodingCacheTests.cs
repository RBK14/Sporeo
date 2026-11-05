using FluentAssertions;
using Sporeo.Location.Infrastructure.Caching;

namespace Sporeo.Location.Infrastructure.Tests.Geocoding;

public sealed class GeocodingCacheTests
{
    [Fact]
    public void CreateKey_ShouldNormalizeVenueAddress()
    {
        GeocodingCache.CreateKey("  The National   Stadium ", null, "WARSAW", " Poland")
            .Should().Be("location:venues:v2:national stadium, warsaw, poland");
    }
}
