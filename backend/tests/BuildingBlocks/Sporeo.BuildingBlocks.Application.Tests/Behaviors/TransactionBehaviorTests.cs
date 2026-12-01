// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Application.Behaviors;
using Sporeo.BuildingBlocks.Domain.Results;

namespace Sporeo.BuildingBlocks.Application.Tests.Behaviors;

public class TransactionBehaviorTests
{
    private sealed record TestCommand : ICommand, ITransactionalCommand;

    [Fact]
    public async Task Handle_WithSuccessfulResult_ShouldRunInsideTransactionAndCommit()
    {
        var (unitOfWork, decisions) = CreateUnitOfWork();
        var behavior = new TransactionBehavior<TestCommand, Result>(unitOfWork);

        var result = await behavior.Handle(
            new TestCommand(),
            _ => Task.FromResult(Result.Success()),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        decisions.Should().Equal(true);
    }

    [Fact]
    public async Task Handle_WithFailedResult_ShouldRollBack()
    {
        var (unitOfWork, decisions) = CreateUnitOfWork();
        var behavior = new TransactionBehavior<TestCommand, Result>(unitOfWork);

        var result = await behavior.Handle(
            new TestCommand(),
            _ => Task.FromResult(Result.Failure(new Error("Test.Code", "Failed"))),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        decisions.Should().Equal(false);
    }

    private static (IUnitOfWork UnitOfWork, List<bool> CommitDecisions) CreateUnitOfWork()
    {
        var decisions = new List<bool>();
        var unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWork.ExecuteInTransactionAsync(
                Arg.Any<Func<CancellationToken, Task<Result>>>(),
                Arg.Any<Func<Result, bool>>(),
                Arg.Any<CancellationToken>())
            .Returns(async call =>
            {
                var operation = call.ArgAt<Func<CancellationToken, Task<Result>>>(0);
                var shouldCommit = call.ArgAt<Func<Result, bool>>(1);

                var result = await operation(call.ArgAt<CancellationToken>(2));
                decisions.Add(shouldCommit(result));
                return result;
            });

        return (unitOfWork, decisions);
    }
}
