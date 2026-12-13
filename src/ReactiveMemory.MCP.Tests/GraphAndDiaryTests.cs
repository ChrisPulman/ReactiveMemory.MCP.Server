// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveMemory.MCP.Core.Tools;

namespace ReactiveMemory.MCP.Tests;

/// <summary>Provides GraphAndDiaryTests behavior.</summary>
public class GraphAndDiaryTests
{
    /// <summary>Expected pair count and graph traversal depth used by these fixtures.</summary>
    private const int ExpectedPairCount = 2;

    /// <summary>Executes the Traverse_And_Tunnel_Stats_Reflect_Shared_Vaults_Across_Sectors operation.</summary>
    /// <returns>The operation result.</returns>
    [Test]
    public async Task Traverse_And_Tunnel_Stats_Reflect_Shared_Vaults_Across_Sectors()
    {
        const string ChromadbSetup = "chromadb-setup";

        const string SectorProject = "sector_project";

        var harness = await TestHarness.CreateAsync();
        await ReactiveMemoryTools.AddDrawerAsync(
            harness.Service,
            "sector_code",
            ChromadbSetup,
            "Code setup details",
            "a.md",
            "test");
        await ReactiveMemoryTools.AddDrawerAsync(
            harness.Service,
            SectorProject,
            ChromadbSetup,
            "Project planning for same vault",
            "b.md",
            "test");
        await ReactiveMemoryTools.AddDrawerAsync(
            harness.Service,
            SectorProject,
            "sprint-planning",
            "Planning notes",
            "c.md",
            "test");

        var traverse = await ReactiveMemoryTools.TraverseAsync(harness.Service, ChromadbSetup);
        var tunnels = await ReactiveMemoryTools.FindTunnelsAsync(harness.Service, "sector_code", SectorProject);
        var stats = await ReactiveMemoryTools.GraphStatsAsync(harness.Service);

        await Assert.That(traverse.Results.Count).IsGreaterThanOrEqualTo(1);
        await Assert.That(tunnels.Tunnels.Count).IsEqualTo(1);
        await Assert.That(stats.TunnelVaults).IsEqualTo(1);
    }

    /// <summary>Executes the Explicit_Tunnels_Can_Be_Created_Listed_Followed_And_Deleted operation.</summary>
    /// <returns>The operation result.</returns>
    [Test]
    public async Task Explicit_Tunnels_Can_Be_Created_Listed_Followed_And_Deleted()
    {
        const string SectorAlpha = "sector_alpha";

        const string Decisions = "decisions";

        var harness = await TestHarness.CreateAsync();
        var source = await ReactiveMemoryTools.AddDrawerAsync(
            harness.Service,
            SectorAlpha,
            Decisions,
            "Alpha decision",
            "alpha.md",
            "test");
        var target = await ReactiveMemoryTools.AddDrawerAsync(
            harness.Service,
            "sector_beta",
            "patterns",
            "Beta pattern",
            "beta.md",
            "test");

        var created = await ReactiveMemoryTools.CreateTunnelAsync(harness.Service, new()
        {
            SourceSector = SectorAlpha,
            SourceVault = Decisions,
            TargetSector = "sector_beta",
            TargetVault = "patterns",
            TunnelType = "reference",
            Description = "Cross-sector relationship",
            CreatedBy = "tester",
            SourceDrawerId = source.DrawerId,
            TargetDrawerId = target.DrawerId,
        });
        var listed = await ReactiveMemoryTools.ListTunnelsAsync(harness.Service, SectorAlpha);
        var followed = await ReactiveMemoryTools.FollowTunnelsAsync(harness.Service, SectorAlpha, Decisions);
        var deleted = await ReactiveMemoryTools.DeleteTunnelAsync(harness.Service, created.Tunnel.TunnelId);

        await Assert.That(created.Success).IsTrue();
        await Assert.That(listed.Tunnels.Count).IsEqualTo(1);
        await Assert.That(followed.ConnectedDrawers.Count).IsEqualTo(ExpectedPairCount);
        await Assert.That(deleted.Success).IsTrue();
    }

    /// <summary>Executes the Diary_Write_And_Read_Return_Latest_Entries operation.</summary>
    /// <returns>The operation result.</returns>
    [Test]
    public async Task Diary_Write_And_Read_Return_Latest_Entries()
    {
        const string Hermes = "Hermes";

        var harness = await TestHarness.CreateAsync();
        await ReactiveMemoryTools.DiaryWriteAsync(
            harness.Service,
            Hermes,
            "SESSION:2026-04-09|built.server|★★★",
            "general");
        await ReactiveMemoryTools.DiaryWriteAsync(
            harness.Service,
            Hermes,
            "SESSION:2026-04-10|verified.tests|★★★★",
            "tests");

        var diary = await ReactiveMemoryTools.DiaryReadAsync(harness.Service, Hermes, ExpectedPairCount);
        var checkpoint = await ReactiveMemoryTools.MemoriesFiledAwayAsync(harness.Service);

        await Assert.That(diary.Agent).IsEqualTo(Hermes);
        await Assert.That(diary.Entries.Count).IsEqualTo(ExpectedPairCount);
        await Assert.That(diary.Entries[0].Topic).IsEqualTo("tests");
        await Assert.That(checkpoint.Found).IsTrue();
    }
}
