// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveMemory.MCP.Core.Tools;

namespace ReactiveMemory.MCP.Tests;

/// <summary>Provides SearchAndDuplicateTests behavior.</summary>
public class SearchAndDuplicateTests
{
    /// <summary>Shared fixture value for project.</summary>
    private const string Project = "project";

    /// <summary>Shared fixture value for backend.</summary>
    private const string Backend = "backend";

    /// <summary>Maximum number of search results requested by search fixtures.</summary>
    private const int SearchResultLimit = 5;

    /// <summary>Executes the Search_Finds_Relevant_Drawer_And_Respects_Filters operation.</summary>
    /// <returns>The operation result.</returns>
    [Test]
    public async Task Search_Finds_Relevant_Drawer_And_Respects_Filters()
    {
        const string Planning = "planning";

        var harness = await TestHarness.CreateAsync();
        await ReactiveMemoryTools.AddDrawerAsync(
            harness.Service,
            Project,
            Backend,
            "JWT authentication tokens for API",
            "a.md",
            "test");
        await ReactiveMemoryTools.AddDrawerAsync(
            harness.Service,
            "notes",
            Planning,
            "Sprint planning timeline and milestones",
            "b.md",
            "test");

        var project = await ReactiveMemoryTools.SearchAsync(
            harness.Service,
            "authentication tokens",
            SearchResultLimit,
            Project);
        var vault = await ReactiveMemoryTools.SearchAsync(
            harness.Service,
            Planning,
            SearchResultLimit,
            null,
            Planning);

        await Assert.That(project.Results.Count).IsEqualTo(1);
        await Assert.That(project.Results[0].DrawerId).IsNotNullOrWhiteSpace();
        await Assert.That(project.Results[0].Sector).IsEqualTo(Project);
        await Assert.That(vault.Results.Count).IsEqualTo(1);
        await Assert.That(vault.Results[0].Vault).IsEqualTo(Planning);
    }

    /// <summary>
    /// Executes the Add_Drawer_Is_Idempotent_For_Equivalent_Content_And_Duplicate_Check_Reports_Match operation.
    /// </summary>
    /// <returns>The operation result.</returns>
    [Test]
    public async Task Add_Drawer_Is_Idempotent_For_Equivalent_Content_And_Duplicate_Check_Reports_Match()
    {
        const string DatabaseMigrationStrategy = "Database migration strategy";

        var harness = await TestHarness.CreateAsync();
        var first = await ReactiveMemoryTools.AddDrawerAsync(
            harness.Service,
            Project,
            Backend,
            DatabaseMigrationStrategy,
            "db.md",
            "test");
        var second = await ReactiveMemoryTools.AddDrawerAsync(
            harness.Service,
            Project,
            Backend,
            DatabaseMigrationStrategy,
            "db.md",
            "test");
        var duplicate = await ReactiveMemoryTools.CheckDuplicateAsync(
            harness.Service,
            DatabaseMigrationStrategy);

        await Assert.That(first.Success).IsTrue();
        await Assert.That(second.Success).IsTrue();
        await Assert.That(second.Reason).IsEqualTo("already_exists");
        await Assert.That(duplicate.IsDuplicate).IsTrue();
        await Assert.That(duplicate.Matches.Count).IsGreaterThanOrEqualTo(1);
    }

    /// <summary>Executes the Relay_Search_Returns_Compact_Routing_Hits operation.</summary>
    /// <returns>The operation result.</returns>
    [Test]
    public async Task Relay_Search_Returns_Compact_Routing_Hits()
    {
        var harness = await TestHarness.CreateAsync();
        await ReactiveMemoryTools.AddDrawerAsync(
            harness.Service,
            Project,
            Backend,
            "JWT authentication tokens for API",
            "a.md",
            "test");

        var relays = await ReactiveMemoryTools.SearchRelaysAsync(
            harness.Service,
            "JWT authentication",
            SearchResultLimit,
            Project,
            Backend);

        await Assert.That(relays.Results.Count).IsGreaterThanOrEqualTo(1);
        await Assert.That(relays.Results[0].Sector).IsEqualTo(Project);
        await Assert.That(relays.Results[0].Vault).IsEqualTo(Backend);
    }
}
