// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MediatR;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Administrators.Commands.CreateAdministrator;
using Sporeo.Identity.Core.Administrators.Commands.GrantAdministrator;
using Sporeo.Identity.Core.Administrators.Commands.RevokeAdministrator;

namespace Sporeo.Identity.AdminCli;

/// <summary>
/// Runs one administrator CLI command and turns its result into a message and an exit code: 0 when it succeeded,
/// 1 otherwise.
/// </summary>
/// <remarks>
/// Neither the message nor the log names the e-mail address: the output of a container ends up in its logs.
/// Each run writes one audit entry at the <see cref="LogLevel.Warning"/> level.
/// </remarks>
public static partial class AdminCliRunner
{
    /// <summary>
    /// The exit code of a command that succeeded, including one that had nothing to change.
    /// </summary>
    public const int Success = 0;

    /// <summary>
    /// The exit code of a command that failed or did not finish its work.
    /// </summary>
    public const int Failure = 1;

    /// <summary>
    /// The log category of the audit entries.
    /// </summary>
    public const string LoggerCategory = "Sporeo.Identity.AdminCli";

    /// <summary>
    /// Runs the command.
    /// </summary>
    /// <param name="services">The root service provider of the CLI host, see <see cref="AdminCliServices.AddAdminCli"/>.</param>
    /// <param name="command">The command to run.</param>
    /// <param name="output">Where the message for the operator goes.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The exit code of the process.</returns>
    public static async Task<int> RunAsync(
        IServiceProvider services,
        AdminCliCommand command,
        TextWriter output,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(output);

        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(LoggerCategory);

        Outcome outcome;
        try
        {
            // The host never starts, so ValidateOnStart does not run by itself. Validating first means a wrong SMTP or
            // frontend setting stops the command before it changes anything, not after the account exists.
            services.GetService<IStartupValidator>()?.Validate();

            await using var scope = services.CreateAsyncScope();
            outcome = await SendAsync(scope.ServiceProvider.GetRequiredService<ISender>(), command, cancellationToken);
        }
        catch (OptionsValidationException exception)
        {
            // The messages name the settings that are wrong, never their values.
            outcome = new Outcome(Failure, null, "InvalidConfiguration", $"The configuration is invalid: {exception.Message}");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogUnexpectedFailure(logger, exception, command.Name);
            outcome = new Outcome(Failure, null, "UnexpectedFailure", "The command failed unexpectedly; see the log for details.");
        }

        LogAudit(logger, command.Name, outcome.UserId, outcome.Name, Environment.UserName);
        await output.WriteLineAsync(outcome.Message);

        return outcome.ExitCode;
    }

    private static Task<Outcome> SendAsync(ISender sender, AdminCliCommand command, CancellationToken cancellationToken) =>
        command.Kind switch
        {
            AdminCliCommandKind.CreateAdmin => CreateAsync(sender, command, cancellationToken),
            AdminCliCommandKind.GrantAdmin => GrantAsync(sender, command, cancellationToken),
            AdminCliCommandKind.RevokeAdmin => RevokeAsync(sender, command, cancellationToken),
            _ => throw new InvalidOperationException($"Unknown administrator CLI command {command.Kind}.")
        };

    private static async Task<Outcome> CreateAsync(ISender sender, AdminCliCommand command, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new CreateAdministratorCommand(command.Email, command.DisplayName ?? AdminCliParser.DefaultDisplayName),
            cancellationToken);
        if (result.IsFailure)
        {
            return Failed(result.Error);
        }

        var userId = result.Value.UserId;

        return result.Value.InvitationSent
            ? new Outcome(
                Success,
                userId,
                "Created",
                $"Created the administrator account {userId}. The e-mail with the link that sets its password was sent.")
            : new Outcome(
                Failure,
                userId,
                "CreatedWithoutInvitation",
                $"Created the administrator account {userId}, but the e-mail with the link that sets its password was not sent. " +
                "Fix the e-mail delivery, then ask for a link with \"Forgot password\" on the sign-in page.");
    }

    private static async Task<Outcome> GrantAsync(ISender sender, AdminCliCommand command, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GrantAdministratorCommand(command.Email), cancellationToken);
        if (result.IsFailure)
        {
            return Failed(result.Error);
        }

        var userId = result.Value.UserId;

        return result.Value.Changed
            ? new Outcome(
                Success,
                userId,
                "Granted",
                $"Granted the Admin role to the account {userId}. Its web sessions receive it on their next refresh.")
            : new Outcome(Success, userId, "Unchanged", $"The account {userId} already has the Admin role; nothing changed.");
    }

    private static async Task<Outcome> RevokeAsync(ISender sender, AdminCliCommand command, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RevokeAdministratorCommand(command.Email), cancellationToken);
        if (result.IsFailure)
        {
            return Failed(result.Error);
        }

        var userId = result.Value.UserId;

        return result.Value.Changed
            ? new Outcome(
                Success,
                userId,
                "Revoked",
                $"Revoked the Admin role of the account {userId} and ended all its sessions. " +
                "Access tokens already issued stay valid until they expire.")
            : new Outcome(Success, userId, "Unchanged", $"The account {userId} does not have the Admin role; nothing changed.");
    }

    private static Outcome Failed(Error error)
    {
        var message = error is ValidationError validationError
            ? string.Join(Environment.NewLine, validationError.Errors.Select(fieldError => fieldError.Message))
            : error.Message;

        return new Outcome(Failure, null, error.Code, message);
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Administrator CLI command {Command} finished with {Outcome} for user {UserId}, run by {OsUser}.")]
    private static partial void LogAudit(ILogger logger, string command, Guid? userId, string outcome, string osUser);

    [LoggerMessage(Level = LogLevel.Error, Message = "Administrator CLI command {Command} failed unexpectedly.")]
    private static partial void LogUnexpectedFailure(ILogger logger, Exception exception, string command);

    private sealed record Outcome(int ExitCode, Guid? UserId, string Name, string Message);
}
