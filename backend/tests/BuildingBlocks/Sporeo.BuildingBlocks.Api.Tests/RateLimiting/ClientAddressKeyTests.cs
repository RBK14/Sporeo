// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using FluentAssertions;
using Sporeo.BuildingBlocks.Api.RateLimiting;

namespace Sporeo.BuildingBlocks.Api.Tests.RateLimiting;

public class ClientAddressKeyTests
{
    [Theory]
    [InlineData("203.0.113.7", "203.0.113.7")]
    [InlineData("::ffff:203.0.113.7", "203.0.113.7")]
    [InlineData("2001:db8:1:2:aaaa::1", "2001:db8:1:2::/64")]
    [InlineData("2001:db8:1:2:bbbb:cccc:dddd:eeee", "2001:db8:1:2::/64")]
    [InlineData("2001:db8:1:3::1", "2001:db8:1:3::/64")]
    [InlineData("fe80::1%3", "fe80::/64")]
    public void From_ShouldKeyAnIpv4AddressByItselfAndAnIpv6AddressByItsNetwork(string address, string expected)
    {
        ClientAddressKey.From(IPAddress.Parse(address)).Should().Be(expected);
    }

    [Fact]
    public void From_ShouldKeepIpv4ClientsApart_WhenTheSocketReportsThemAsIpv4MappedAddresses()
    {
        // Their /64 network would be ::/64 for every IPv4 client.
        var first = ClientAddressKey.From(IPAddress.Parse("::ffff:203.0.113.7"));
        var second = ClientAddressKey.From(IPAddress.Parse("::ffff:198.51.100.9"));

        first.Should().NotBe(second);
    }

    [Fact]
    public void From_ShouldBeUnknown_WhenTheAddressIsMissing()
    {
        ClientAddressKey.From(null).Should().Be("unknown");
    }
}
