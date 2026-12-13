// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveMemory.MCP.Core.Tools;

namespace ReactiveMemory.MCP.Tests;

/// <summary>Provides DrawerCrudAndHooksTests behavior.</summary>
public class DrawerCrudAndHooksTests
{
    /// <summary>Shared fixture value for shared.</summary>
    private const string Shared = "shared";

    /// <summary>Shared fixture value for decisions.</summary>
    private const string Decisions = "decisions";

    /// <summary>Shared fixture value for second.</summary>
    private const string Second = "second";

    /// <summary>Maximum number of drawers requested by the CRUD listing test.</summary>
    private const int DrawerListLimit = 10;

    /// <summary>Executes the Drawer_Crud_And_Hook_Settings_Work_End_To_End operation.</summary>
    /// <returns>The operation result.</returns>
    [Test]
    public async Task Drawer_Crud_And_Hook_Settings_Work_End_To_End()
    {
        var harness = await TestHarness.CreateAsync();
        var added = await ReactiveMemoryTools.AddDrawerAsync(
            harness.Service,
            "sector_alpha",
            "vault_one",
            "Alpha content",
            "alpha.md",
            "tester");

        var fetched = await ReactiveMemoryTools.GetDrawerAsync(harness.Service, added.DrawerId);
        var listed = await ReactiveMemoryTools.ListDrawersAsync(
            harness.Service,
            "sector_alpha",
            "vault_one",
            DrawerListLimit);
        var updated = await ReactiveMemoryTools.UpdateDrawerAsync(
            harness.Service,
            added.DrawerId,
            "Updated alpha content",
            "sector_beta",
            "vault_two");
        var settings = await ReactiveMemoryTools.HookSettingsAsync(
            harness.Service,
            silentSave: false,
            desktopToast: true);
        var reconnect = await ReactiveMemoryTools.ReconnectAsync(harness.Service);
        var deleted = await ReactiveMemoryTools.DeleteDrawerAsync(harness.Service, added.DrawerId);

        await Assert.That(fetched.Found).IsTrue();
        await Assert.That(listed.Total).IsEqualTo(1);
        await Assert.That(updated.Success).IsTrue();
        await Assert.That(updated.Drawer!.Sector).IsEqualTo("sector_beta");
        await Assert.That(updated.Drawer!.Vault).IsEqualTo("vault_two");
        await Assert.That(settings.Updated).IsTrue();
        await Assert.That(settings.SilentSave).IsFalse();
        await Assert.That(settings.DesktopToast).IsTrue();
        await Assert.That(reconnect.Success).IsTrue();
        await Assert.That(deleted.Success).IsTrue();
    }

    /// <summary>Verifies that drawers with an identical long prefix can coexist and be retried.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddDrawer_SharedLongPrefix_StoresDistinctMemories()
    {
        var harness = await TestHarness.CreateAsync();
        const string prefix = "A shared project journal header used by every agent for this repository's " +
            "international integration work. ";
        var first = await harness.Service.AddDrawerAsync(
            Shared,
            Decisions,
            $"{prefix}First decision.",
            null,
            "first");
        var second = await harness.Service.AddDrawerAsync(
            Shared,
            Decisions,
            $"{prefix}Second decision.",
            null,
            Second);
        var retry = await harness.Service.AddDrawerAsync(
            Shared,
            Decisions,
            $"{prefix}Second decision.",
            null,
            Second);

        await Assert.That(first.DrawerId).IsNotEqualTo(second.DrawerId);
        await Assert.That(retry.DrawerId).IsEqualTo(second.DrawerId);
        await Assert.That(retry.Reason).IsEqualTo("already_exists");
    }

    /// <summary>Verifies that refiling a drawer already stored by version 1.1 reuses its identifier.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddDrawer_WithLegacyRecord_ReusesExistingId()
    {
        const string legacyId = "drawer_shared_decisions_cd4d76df26f3885a1b302987";
        var harness = await TestHarness.CreateAsync(static options =>
        {
            _ = Directory.CreateDirectory(options.CorePath);
            File.WriteAllText(
                options.DrawerStorePath,
                "[{\"id\":\"drawer_shared_decisions_cd4d76df26f3885a1b302987\",\"sector\":\"shared\",\"v" +
                "ault\":\"decisions\",\r\n  \"text\":\"An existing " +
                "decision\",\"sourceFile\":\"old.md\",\"addedBy\":\"first\",\r\n  " +
                "\"filedAt\":\"2026-01-01T00:00:00.0000000+00:00\",\"date\":\"2026-01-01\"}]");
        });

        var result = await harness.Service.AddDrawerAsync(Shared, Decisions, "An existing decision", null, Second);

        await Assert.That(result.DrawerId).IsEqualTo(legacyId);
        await Assert.That(result.Reason).IsEqualTo("already_exists");
    }

    /// <summary>
    /// Verifies that concurrent field updates preserve both edits and the corresponding search results.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UpdateDrawer_ConcurrentChanges_PreservesBothEditsInSearch()
    {
        const string SharedLaunchChecklist = "Shared launch checklist";

        const string Release = "release";

        var harness = await TestHarness.CreateAsync();
        var added = await harness.Service.AddDrawerAsync("project", Decisions, "Initial roadmap", null, null);

        await Task.WhenAll(
            harness.Service.UpdateDrawerAsync(added.DrawerId, SharedLaunchChecklist, null, null),
            harness.Service.UpdateDrawerAsync(added.DrawerId, null, Release, null));

        var drawer = await harness.Service.GetDrawerAsync(added.DrawerId);
        var search = await harness.Service.SearchAsync(SharedLaunchChecklist, 1, Release, Decisions);
        var relays = await harness.Service.SearchRelaysAsync(SharedLaunchChecklist, 1, Release, Decisions);
        await Assert.That(drawer.Drawer!.Text).IsEqualTo(SharedLaunchChecklist);
        await Assert.That(search.Results.Select(static hit => hit.DrawerId)).IsEquivalentTo([added.DrawerId]);
        await Assert.That(relays.Results.Select(static hit => hit.DrawerId)).IsEquivalentTo([added.DrawerId]);
    }
}
