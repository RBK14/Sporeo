// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.Identity.Core.Administrators;

namespace Sporeo.Identity.Core.Tests.Administrators;

public sealed class AdministratorRulesTests
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(5, true)]
    public void CanRemoveAdministrator_ShouldKeepAtLeastOne(int administratorCount, bool expected)
    {
        AdministratorRules.CanRemoveAdministrator(administratorCount).Should().Be(expected);
    }
}
