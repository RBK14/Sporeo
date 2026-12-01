// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sporeo.Identity.Infrastructure.Configuration;

namespace Sporeo.Identity.Infrastructure.Tests.Configuration;

/// <summary>
/// The <c>Identity:Accounts:EmailConfirmation</c> settings as <c>AddAccounts</c> binds them.
/// Only the options are resolved, so no database is needed.
/// </summary>
public sealed class EmailConfirmationOptionsTests
{
    [Fact]
    public void Options_WhenRequired_ShouldRequireConfirmedAddressesForSignIn()
    {
        using var provider = CreateProvider(new Dictionary<string, string?>
        {
            ["Identity:Accounts:EmailConfirmation:Required"] = "true"
        });

        provider.GetRequiredService<IOptions<IdentityOptions>>().Value.SignIn.RequireConfirmedEmail.Should().BeTrue();
    }

    [Fact]
    public void Options_ByDefault_ShouldNotRequireConfirmedAddresses()
    {
        using var provider = CreateProvider();

        provider.GetRequiredService<IOptions<IdentityOptions>>().Value.SignIn.RequireConfirmedEmail.Should().BeFalse();
    }

    [Theory]
    [InlineData("00:30:00")]
    [InlineData("8.00:00:00")]
    public void Options_WithLifespanOutOfRange_ShouldFailValidation(string lifespan)
    {
        using var provider = CreateProvider(new Dictionary<string, string?>
        {
            ["Identity:Accounts:EmailConfirmation:TokenLifespan"] = lifespan
        });

        var act = () => provider.GetRequiredService<IOptions<EmailConfirmationOptions>>().Value;

        act.Should().Throw<OptionsValidationException>();
    }

    private static ServiceProvider CreateProvider(IDictionary<string, string?>? settings = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings ?? new Dictionary<string, string?>())
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAccounts(configuration);

        return services.BuildServiceProvider();
    }
}
