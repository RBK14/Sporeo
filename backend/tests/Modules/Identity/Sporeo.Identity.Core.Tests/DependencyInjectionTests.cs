using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sporeo.BuildingBlocks.Application.Behaviors;

namespace Sporeo.Identity.Core.Tests;

public sealed class DependencyInjectionTests
{
    [Fact]
    public void AddCore_ShouldRegisterMediator()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(typeof(ILogger<>), typeof(Logger<>));
        using var provider = services.AddCore().BuildServiceProvider();

        provider.GetService<IMediator>().Should().NotBeNull();
    }

    [Fact]
    public void AddCore_ShouldRegisterValidationBehavior()
    {
        var services = new ServiceCollection().AddCore();

        services.Should().Contain(descriptor =>
            descriptor.ServiceType == typeof(IPipelineBehavior<,>) &&
            descriptor.ImplementationType == typeof(ValidationBehavior<,>));
    }
}
