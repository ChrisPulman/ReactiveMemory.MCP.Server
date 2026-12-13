// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveMemory.MCP.Core.Tools;

namespace ReactiveMemory.MCP.Tests;

/// <summary>Provides KnowledgeGraphTests behavior.</summary>
public class KnowledgeGraphTests
{
    /// <summary>Shared fixture value for ReactiveMemory.</summary>
    private const string ReactiveMemoryValue = "ReactiveMemory";

    /// <summary>Executes the Knowledge_Graph_Can_Add_Query_Invalidate_And_Readd_Facts operation.</summary>
    /// <returns>The operation result.</returns>
    [Test]
    public async Task Knowledge_Graph_Can_Add_Query_Invalidate_And_Readd_Facts()
    {
        const string DrChen = "Dr. Chen";

        const string WorksOn = "works_on";

        const string ProjectAtlas = "Project Atlas";

        var harness = await TestHarness.CreateAsync();

        var added = await ReactiveMemoryTools.KnowledgeGraphAddAsync(
            harness.Service,
            DrChen,
            WorksOn,
            ProjectAtlas,
            "2026-01-01",
            "vault-decisions");
        var query = await ReactiveMemoryTools.KnowledgeGraphQueryAsync(harness.Service, DrChen);
        await ReactiveMemoryTools.KnowledgeGraphInvalidateAsync(
            harness.Service,
            DrChen,
            WorksOn,
            ProjectAtlas,
            "2026-02-01");
        var stats = await ReactiveMemoryTools.KnowledgeGraphStatsAsync(harness.Service);
        var readd = await ReactiveMemoryTools.KnowledgeGraphAddAsync(
            harness.Service,
            DrChen,
            WorksOn,
            ProjectAtlas,
            "2026-03-01",
            "vault-roadmap");

        await Assert.That(added.Success).IsTrue();
        await Assert.That(query.Facts.Count).IsEqualTo(1);
        await Assert.That(query.Facts[0].SourceVault).IsEqualTo("vault-decisions");
        await Assert.That(stats.ExpiredFacts).IsEqualTo(1);
        await Assert.That(readd.TripleId).IsNotEqualTo(added.TripleId);
    }

    /// <summary>
    /// Executes the Knowledge_Graph_Query_Defaults_To_Current_Facts_And_Reports_Missing_Invalidations operation.
    /// </summary>
    /// <returns>The operation result.</returns>
    [Test]
    public async Task Knowledge_Graph_Query_Defaults_To_Current_Facts_And_Reports_Missing_Invalidations()
    {
        const string Agent = "Agent";

        const string LegacyTool = "Legacy Tool";

        var harness = await TestHarness.CreateAsync();
        await ReactiveMemoryTools.KnowledgeGraphAddAsync(
            harness.Service,
            Agent,
            "uses",
            LegacyTool,
            "2026-01-01",
            "vault-old");
        await ReactiveMemoryTools.KnowledgeGraphInvalidateAsync(
            harness.Service,
            Agent,
            "uses",
            LegacyTool,
            "2026-02-01");
        await ReactiveMemoryTools.KnowledgeGraphAddAsync(
            harness.Service,
            Agent,
            "uses",
            ReactiveMemoryValue,
            "2026-03-01",
            "vault-new");

        var current = await ReactiveMemoryTools.KnowledgeGraphQueryAsync(harness.Service, Agent, null, "outgoing");
        var historical = await ReactiveMemoryTools.KnowledgeGraphQueryAsync(
            harness.Service,
            Agent,
            "2026-01-15",
            "outgoing");
        var missing = await ReactiveMemoryTools.KnowledgeGraphInvalidateAsync(
            harness.Service,
            Agent,
            "uses",
            "Unknown Tool",
            "2026-04-01");

        await Assert.That(current.Facts.Count).IsEqualTo(1);
        await Assert.That(current.Facts[0].Object).IsEqualTo(ReactiveMemoryValue);
        await Assert.That(historical.Facts.Count).IsEqualTo(1);
        await Assert.That(historical.Facts[0].Object).IsEqualTo(LegacyTool);
        await Assert.That(missing.Success).IsFalse();
        await Assert.That(missing.Error).IsNotNull();
    }

    /// <summary>Executes the Knowledge_Graph_Add_Defaults_Valid_From_To_Today operation.</summary>
    /// <returns>The operation result.</returns>
    [Test]
    public async Task Knowledge_Graph_Add_Defaults_Valid_From_To_Today()
    {
        var harness = await TestHarness.CreateAsync();
        await ReactiveMemoryTools.KnowledgeGraphAddAsync(
            harness.Service,
            ReactiveMemoryValue,
            "supports",
            "Prompt Reaction",
            null,
            "vault-protocol");

        var timeline = await ReactiveMemoryTools.KnowledgeGraphTimelineAsync(harness.Service, ReactiveMemoryValue);

        await Assert.That(timeline.Timeline.Count).IsEqualTo(1);
        await Assert.That(timeline.Timeline[0].ValidFrom).IsEqualTo(DateOnly.FromDateTime(DateTime.UtcNow)
            .ToString("yyyy-MM-dd"));
    }
}
