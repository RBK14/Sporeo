// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Infrastructure.Accounts;

/// <summary>
/// The format of the token in an e-mail link. Identity tokens are base64 with '+', '/' and '=';
/// base64url keeps the link intact in every mail client.
/// </summary>
internal static class EmailLinkTokens
{
    /// <summary>Creates the ticket of a link that carries <paramref name="token"/> encoded for the link.</summary>
    public static EmailLinkTicket CreateTicket(User user, string token, TimeSpan lifespan) =>
        new(user.Id, user.Email!, WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token)), lifespan);

    /// <summary>Decodes a token taken from a link; false when it is not base64url.</summary>
    public static bool TryDecode(string token, out string decoded)
    {
        try
        {
            decoded = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            return true;
        }
        catch (FormatException)
        {
            decoded = string.Empty;
            return false;
        }
    }
}
