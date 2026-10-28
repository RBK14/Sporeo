using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using FluentAssertions;

namespace Sporeo.AppHost.Tests;

/// <summary>
/// Checks the resource model of the AppHost only: nothing starts, so neither Docker nor the services are needed.
/// </summary>
public sealed class ResourceModelTests
{
    // The resources that run one job and exit.
    private static readonly string[] Tasks =
    [
        "fixtures-migrator",
        "location-migrator",
        "identity-migrator",
        "identity-admin-cli"
    ];

    [Fact]
    public async Task EveryPort_ShouldBelongToOneResourceOnly()
    {
        // Aspire puts a proxy on the port of each endpoint. When two resources declare the same port, whichever takes it
        // first owns the proxy, and a proxy owned by a resource that has exited holds every connection to the other.
        await using var builder = await CreateBuilderAsync();

        var shared = builder.Resources
            .SelectMany(resource => resource.Annotations.OfType<EndpointAnnotation>()
                .Where(endpoint => endpoint.Port is not null)
                .Select(endpoint => (endpoint.Port, Resource: resource.Name)))
            .GroupBy(endpoint => endpoint.Port)
            .Where(group => group.Select(endpoint => endpoint.Resource).Distinct().Count() > 1)
            .Select(group => $"{group.Key}: {string.Join(", ", group.Select(endpoint => endpoint.Resource).Distinct())}");

        shared.Should().BeEmpty();
    }

    [Fact]
    public async Task EveryTask_ShouldHaveNoEndpoints()
    {
        await using var builder = await CreateBuilderAsync();

        var projects = builder.Resources.OfType<ProjectResource>().ToDictionary(project => project.Name);

        projects.Keys.Should().Contain(Tasks);
        projects.Values.Where(project => Tasks.Contains(project.Name)).Should().AllSatisfy(task =>
            task.Annotations.OfType<EndpointAnnotation>().Should().BeEmpty(task.Name));
    }

    // A project run by two resources gives both the endpoints of its launch profile, so they share its ports. Each
    // task has a project of its own instead of running a service in another role.
    [Fact]
    public async Task EveryProject_ShouldBeRunByOneResourceOnly()
    {
        await using var builder = await CreateBuilderAsync();

        var shared = builder.Resources.OfType<ProjectResource>()
            .GroupBy(project => project.GetProjectMetadata().ProjectPath, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => $"{Path.GetFileName(group.Key)}: {string.Join(", ", group.Select(project => project.Name))}");

        shared.Should().BeEmpty();
    }

    private static async Task<IDistributedApplicationTestingBuilder> CreateBuilderAsync() =>
        await DistributedApplicationTestingBuilder.CreateAsync<Projects.Sporeo_AppHost>();
}
