using System.Collections.Concurrent;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.AdminCli;
using Sporeo.Identity.Core.Administrators.Commands.CreateAdministrator;
using Sporeo.Identity.Core.Administrators.Commands.GrantAdministrator;
using Sporeo.Identity.Core.Administrators.Commands.RevokeAdministrator;
using Sporeo.Identity.Core.Administrators.Model;
using Sporeo.Identity.Core.Common;

namespace Sporeo.Identity.AdminCli.Tests;

public sealed class AdminCliRunnerTests
{
    private const string Email = "admin@sporeo.app";

    private readonly ISender _sender = Substitute.For<ISender>();
    private readonly CapturingLoggerProvider _logs = new();
    private readonly StringWriter _output = new();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact]
    public async Task RunAsync_WhenTheAdministratorIsCreated_ShouldExitWithSuccess()
    {
        _sender.Send(Arg.Any<CreateAdministratorCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success(new CreatedAdministrator(_userId, InvitationSent: true)));

        var exitCode = await RunAsync(new AdminCliCommand(AdminCliCommandKind.CreateAdmin, Email, "Ops"));

        exitCode.Should().Be(AdminCliRunner.Success);
        _output.ToString().Should().Contain(_userId.ToString());
        await _sender.Received(1).Send(new CreateAdministratorCommand(Email, "Ops"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RunAsync_WhenTheInvitationIsNotSent_ShouldExitWithFailureAndPointToThePasswordReset()
    {
        _sender.Send(Arg.Any<CreateAdministratorCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success(new CreatedAdministrator(_userId, InvitationSent: false)));

        var exitCode = await RunAsync(new AdminCliCommand(AdminCliCommandKind.CreateAdmin, Email, "Ops"));

        exitCode.Should().Be(AdminCliRunner.Failure);
        _output.ToString().Should().Contain("Forgot password");
    }

    [Theory]
    [InlineData(AdminCliCommandKind.GrantAdmin, true)]
    [InlineData(AdminCliCommandKind.GrantAdmin, false)]
    [InlineData(AdminCliCommandKind.RevokeAdmin, true)]
    [InlineData(AdminCliCommandKind.RevokeAdmin, false)]
    public async Task RunAsync_RoleCommand_ShouldSucceedWhetherOrNotTheRoleChanged(AdminCliCommandKind kind, bool changed)
    {
        var change = Result.Success(new AdministratorChange(_userId, changed));
        _sender.Send(Arg.Any<GrantAdministratorCommand>(), Arg.Any<CancellationToken>()).Returns(change);
        _sender.Send(Arg.Any<RevokeAdministratorCommand>(), Arg.Any<CancellationToken>()).Returns(change);

        var exitCode = await RunAsync(new AdminCliCommand(kind, Email));

        exitCode.Should().Be(AdminCliRunner.Success);
        _output.ToString().Should().Contain(changed ? _userId.ToString() : "nothing changed");
    }

    [Fact]
    public async Task RunAsync_WhenTheCommandFails_ShouldExitWithFailureAndTheMessage()
    {
        _sender.Send(Arg.Any<RevokeAdministratorCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<AdministratorChange>(Errors.Account.LastAdministrator));

        var exitCode = await RunAsync(new AdminCliCommand(AdminCliCommandKind.RevokeAdmin, Email));

        exitCode.Should().Be(AdminCliRunner.Failure);
        _output.ToString().Should().Contain(Errors.Account.LastAdministrator.Message);
    }

    [Fact]
    public async Task RunAsync_WhenValidationFails_ShouldPrintTheFieldMessages()
    {
        _sender.Send(Arg.Any<GrantAdministratorCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<AdministratorChange>(
                new ValidationError([new Error("Account.InvalidEmail", "'Email' is not a valid email address.")])));

        var exitCode = await RunAsync(new AdminCliCommand(AdminCliCommandKind.GrantAdmin, "not-an-address"));

        exitCode.Should().Be(AdminCliRunner.Failure);
        _output.ToString().Should().Contain("'Email' is not a valid email address.");
    }

    [Fact]
    public async Task RunAsync_WhenTheCommandThrows_ShouldExitWithFailure()
    {
        _sender.Send(Arg.Any<GrantAdministratorCommand>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Database unavailable."));

        var exitCode = await RunAsync(new AdminCliCommand(AdminCliCommandKind.GrantAdmin, Email));

        exitCode.Should().Be(AdminCliRunner.Failure);
        _logs.Entries.Should().Contain(entry => entry.Level == LogLevel.Error);
    }

    [Fact]
    public async Task RunAsync_ShouldWriteOneAuditEntryWithoutTheAddress()
    {
        _sender.Send(Arg.Any<GrantAdministratorCommand>(), Arg.Any<CancellationToken>())
            .Returns(Result.Success(new AdministratorChange(_userId, Changed: true)));

        await RunAsync(new AdminCliCommand(AdminCliCommandKind.GrantAdmin, Email));

        var audit = _logs.Entries.Should().ContainSingle(entry => entry.Level == LogLevel.Warning).Subject;
        audit.Category.Should().Be(AdminCliRunner.LoggerCategory);
        audit.Message.Should().Contain("grant-admin").And.Contain(_userId.ToString()).And.Contain(Environment.UserName);
        _logs.Entries.Should().NotContain(entry => entry.Message.Contains(Email));
        _output.ToString().Should().NotContain(Email);
    }

    private async Task<int> RunAsync(AdminCliCommand command)
    {
        var services = new ServiceCollection()
            .AddLogging(logging => logging.AddProvider(_logs))
            .AddSingleton(_sender)
            .BuildServiceProvider();
        await using var _ = services;

        return await AdminCliRunner.RunAsync(services, command, _output);
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        private readonly ConcurrentQueue<(string Category, LogLevel Level, string Message)> _entries = new();

        public IReadOnlyList<(string Category, LogLevel Level, string Message)> Entries => _entries.ToArray();

        public ILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, _entries);

        public void Dispose()
        {
        }

        private sealed class CapturingLogger(
            string category,
            ConcurrentQueue<(string Category, LogLevel Level, string Message)> entries) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter) =>
                entries.Enqueue((category, logLevel, formatter(state, exception)));
        }
    }
}
