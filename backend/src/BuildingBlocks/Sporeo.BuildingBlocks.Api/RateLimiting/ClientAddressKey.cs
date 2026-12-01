// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Net;

namespace Sporeo.BuildingBlocks.Api.RateLimiting;

/// <summary>
/// The partition key of a client address. An IPv6 client usually holds a whole /64 network and may send each request
/// from another address of it, so IPv6 addresses count by their network; IPv4 addresses count one by one.
/// </summary>
public static class ClientAddressKey
{
    /// <summary>
    /// The length of the IPv6 prefix a client is counted by: the network a provider hands one subscriber.
    /// </summary>
    public const int Ipv6PrefixLength = 64;

    private const int Ipv6PrefixBytes = Ipv6PrefixLength / 8;

    /// <summary>
    /// Gets the key of <paramref name="address"/>: the IPv4 address itself, or the /64 network of an IPv6 address
    /// (e.g. <c>2001:db8:1:2::/64</c>).
    /// </summary>
    /// <param name="address">The client address; <see langword="null"/> when the server knows none.</param>
    /// <returns>The key, <c>unknown</c> for a missing address.</returns>
    public static string From(IPAddress? address)
    {
        if (address is null)
        {
            return "unknown";
        }

        // A dual-mode socket reports an IPv4 client as ::ffff:a.b.c.d, whose /64 network would be the same for every
        // IPv4 client.
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetworkV6)
        {
            return address.ToString();
        }

        // The scope of a link-local address is left out with the host part.
        var bytes = address.GetAddressBytes();
        Array.Clear(bytes, Ipv6PrefixBytes, bytes.Length - Ipv6PrefixBytes);

        return string.Create(CultureInfo.InvariantCulture, $"{new IPAddress(bytes)}/{Ipv6PrefixLength}");
    }
}
