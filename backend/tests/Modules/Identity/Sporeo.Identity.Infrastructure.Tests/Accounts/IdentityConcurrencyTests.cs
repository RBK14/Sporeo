using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Identity.Infrastructure.Accounts;
using Sporeo.Identity.Infrastructure.Persistence;

namespace Sporeo.Identity.Infrastructure.Tests.Accounts;

public sealed class IdentityConcurrencyTests : IAsyncLifetime
{
    private static readonly IdentityResult ConcurrencyFailure =
        IdentityResult.Failed(new IdentityErrorDescriber().ConcurrencyFailure());

    private readonly ServiceProvider _provider = AccountsTestHost.Create();
    private AsyncServiceScope _scope;
    private IdentityDbContext _dbContext = null!;
    private User _user = null!;

    public async Task InitializeAsync()
    {
        _scope = _provider.CreateAsyncScope();
        _dbContext = _scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        var userManager = _scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        _user = new User { UserName = "player@sporeo.local", Email = "player@sporeo.local" };
        (await userManager.CreateAsync(_user)).Succeeded.Should().BeTrue();
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _provider.DisposeAsync();
    }

    [Fact]
    public async Task WriteAsync_AfterConcurrencyFailure_ShouldReloadAndRetry()
    {
        // Another request changes the account behind the tracked entity.
        await using (var other = _provider.CreateAsyncScope())
        {
            var userManager = other.ServiceProvider.GetRequiredService<UserManager<User>>();
            var stored = await userManager.FindByIdAsync(_user.Id.ToString());
            await userManager.AccessFailedAsync(stored!);
        }

        var calls = 0;
        await IdentityConcurrency.WriteAsync(
            _dbContext,
            _user,
            () => Task.FromResult(++calls == 1 ? ConcurrencyFailure : IdentityResult.Success),
            "Test write");

        calls.Should().Be(2);
        _user.AccessFailedCount.Should().Be(1, "the retry runs on the account read again");
    }

    [Fact]
    public async Task WriteAsync_OnOtherFailure_ShouldThrowWithoutRetry()
    {
        var calls = 0;

        var act = () => IdentityConcurrency.WriteAsync(
            _dbContext,
            _user,
            () =>
            {
                calls++;
                return Task.FromResult(IdentityResult.Failed(new IdentityErrorDescriber().DefaultError()));
            },
            "Test write");

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Test write failed*");
        calls.Should().Be(1);
    }

    [Fact]
    public async Task WriteAsync_WhenConflictsPersist_ShouldThrowAfterTenAttempts()
    {
        var calls = 0;

        var act = () => IdentityConcurrency.WriteAsync(
            _dbContext,
            _user,
            () =>
            {
                calls++;
                return Task.FromResult(ConcurrencyFailure);
            },
            "Test write");

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*kept conflicting*");
        calls.Should().Be(10);
    }
}
