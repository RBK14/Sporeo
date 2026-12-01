// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using OpenIddict.Server;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Sporeo.Identity.Infrastructure.Tokens;

/// <summary>
/// Lists the endpoints of the discovery document under the configured issuer. OpenIddict builds them from the host
/// of the request, which behind the gateway is the internal address of the service (<c>identity-api:8080</c>), so
/// the clients and the resource services would be sent to an address they cannot reach.
/// </summary>
internal sealed class AttachEndpointsToIssuer : IOpenIddictServerHandler<HandleConfigurationRequestContext>
{
    /// <summary>
    /// Gets the descriptor that runs the handler right before OpenIddict attaches the endpoints.
    /// </summary>
    public static OpenIddictServerHandlerDescriptor Descriptor { get; }
        = OpenIddictServerHandlerDescriptor.CreateBuilder<HandleConfigurationRequestContext>()
            .UseSingletonHandler<AttachEndpointsToIssuer>()
            .SetOrder(OpenIddictServerHandlers.Discovery.AttachEndpoints.Descriptor.Order - 500)
            .SetType(OpenIddictServerHandlerType.Custom)
            .Build();

    /// <inheritdoc />
    public ValueTask HandleAsync(HandleConfigurationRequestContext context)
    {
        // Only the discovery document: the endpoints themselves are still matched against the request.
        if (context.Options.Issuer is { } issuer)
        {
            context.BaseUri = issuer;
        }

        return ValueTask.CompletedTask;
    }
}
