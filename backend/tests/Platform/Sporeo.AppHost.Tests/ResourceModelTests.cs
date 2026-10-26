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
    // The resources that run a project in another role than its main one and exit.
    private static readonly string[] Tasks =
    [
        "fixtures-migration-task",
        "location-migration-task",
        "identity-migration-task",
        "identity-admin-cli"
    ];

    [Fact]
    public async Task EveryPort_ShouldBelongToOneResourceOnly()
    {
        // Aspire puts a proxy on the port of each endpoint. When two resources declare the same port, whichever takes it
        // first owns the proxy, and a proxy owned by a finished task holds every connection to the service.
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
    public async Task EveryTask_ShouldRunWithTheTasksProfileWithoutEndpoints()
    {
        await using var builder = await CreateBuilderAsync();

        var projects = builder.Resources.OfType<ProjectResource>().ToDictionary(project => project.Name);

        projects.Keys.Should().Contain(Tasks);
        projects.Values.Where(project => Tasks.Contains(project.Name)).Should().AllSatisfy(task =>
        {
            task.Annotations.OfType<LaunchProfileAnnotation>().Should().ContainSingle(task.Name)
                .Which.LaunchProfileName.Should().Be("tasks", task.Name);
            task.Annotations.OfType<EndpointAnnotation>().Should().BeEmpty(task.Name);
        });
    }

    private static async Task<IDistributedApplicationTestingBuilder> CreateBuilderAsync() =>
        await DistributedApplicationTestingBuilder.CreateAsync<Projects.Sporeo_AppHost>();
}
