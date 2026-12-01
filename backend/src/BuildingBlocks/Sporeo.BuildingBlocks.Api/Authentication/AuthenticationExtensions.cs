// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Application.Abstractions.Identity;

namespace Sporeo.BuildingBlocks.Api.Authentication;

/// <summary>
/// The authentication of the module APIs with the access tokens of the Sporeo Identity service, the shared
/// authorization policies and the <see cref="IUserContext"/> of the current request.
/// </summary>
public static class AuthenticationExtensions
{
    /// <summary>
    /// Registers <see cref="IUserContext"/>, read from the <c>sub</c> claim of the authenticated request. It works with
    /// any authentication scheme, so the Identity service uses it with its own token validation.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddBuildingBlocksUserContext(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.TryAddScoped<IUserContext, HttpUserContext>();

        return services;
    }

    /// <summary>
    /// Registers the policies of <see cref="AuthorizationPolicies"/>. Called by
    /// <see cref="AddBuildingBlocksJwtAuthentication"/>; a module with another authentication scheme calls it itself.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddBuildingBlocksAuthorization(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(AuthorizationPolicies.Admin, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(AuthorizationPolicies.AdminRole));

        return services;
    }

    /// <summary>
    /// Makes JwtBearer, configured by the validated <see cref="JwtAuthenticationOptions"/>, the default
    /// authentication scheme and registers the policies of <see cref="AuthorizationPolicies"/>.
    /// </summary>
    /// <remarks>
    /// The signing keys and the issuer come from the discovery document of <see cref="JwtAuthenticationOptions.Authority"/>.
    /// The claims keep their names (<see cref="SporeoClaimTypes"/>), and only access tokens (<c>typ</c> <c>at+jwt</c>)
    /// are accepted. The module still calls <c>UseAuthentication</c> and <c>UseAuthorization</c>, and
    /// <see cref="AddBuildingBlocksUserContext"/> when it reads the current user.
    /// </remarks>
    /// <example>
    /// <code>
    /// builder.Services
    ///     .AddBuildingBlocksJwtAuthentication(builder.Configuration)
    ///     .AddBuildingBlocksUserContext();
    /// </code>
    /// </example>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration holding the <c>Authentication:Jwt</c> section.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddBuildingBlocksJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<JwtAuthenticationOptions>()
            .Bind(configuration.GetSection(JwtAuthenticationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<JwtAuthenticationOptions>, JwtAuthenticationOptionsValidator>());

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();
        services.ConfigureOptions<ConfigureJwtBearerOptions>();

        return services.AddBuildingBlocksAuthorization();
    }
}
