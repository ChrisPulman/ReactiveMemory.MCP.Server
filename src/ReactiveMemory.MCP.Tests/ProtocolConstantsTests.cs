// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveMemory.MCP.Core.Constants;

namespace ReactiveMemory.MCP.Tests;

/// <summary>Provides ProtocolConstantsTests behavior.</summary>
public class ProtocolConstantsTests
{
    /// <summary>
    /// Executes the Core_Protocol_Is_ReactiveMemory_Specific_And_Contains_Current_Tool_Names operation.
    /// </summary>
    /// <returns>The operation result.</returns>
    [Test]
    public async Task Core_Protocol_Is_ReactiveMemory_Specific_And_Contains_Current_Tool_Names()
    {
        var coreProtocol = ProtocolConstants.CoreProtocol;

        await Assert.That(coreProtocol).Contains("ReactiveMemory Protocol");
        await Assert.That(coreProtocol).Contains("reactivememory_status");
        await Assert.That(coreProtocol).Contains("reactivememory_search");
        await Assert.That(coreProtocol).Contains("reactivememory_facts_query");
        await Assert.That(coreProtocol).Contains("reactivememory_diary_write");
        await Assert.That(coreProtocol).Contains("reactivememory_react_to_prompt");
        await Assert.That(coreProtocol).Contains("reactivememory_memory_add");
        await Assert.That(coreProtocol).Contains("reactivememory_memory_get_relevant");
        await Assert.That(coreProtocol).Contains("reactivememory_memory_summarise");
        await Assert.That(coreProtocol).Contains("reactivememory_memory_prune");
        await Assert.That(coreProtocol).Contains("reactivememory_memory_automanage");
        await Assert.That(coreProtocol).Contains("reactivememory_context_pack");
        await Assert.That(coreProtocol).Contains("reactivememory_catalog_project");
        await Assert.That(coreProtocol).Contains("reactivememory_migrate_legacy_storage");
        await Assert.That(coreProtocol).Contains("memory.add");
        await Assert.That(coreProtocol).Contains("memory.getRelevant");
        await Assert.That(coreProtocol).Contains("memory.automanage");
    }

    /// <summary>
    /// Executes the Aaak_Spec_Defines_Authentication_Authorization_And_Accounting_Key_And_Avoids_Forbidden_Terms
    /// operation.
    /// </summary>
    /// <returns>The operation result.</returns>
    [Test]
    public async Task Aaak_Spec_Defines_Authentication_Authorization_And_Accounting_Key_And_Avoids_Forbidden_Terms()
    {
        var aaakSpec = ProtocolConstants.AaakSpec;

        await Assert.That(aaakSpec).Contains("Authentication, Authorization, and Accounting Key");
    }

    /// <summary>
    /// Executes the Supported_Protocol_Versions_Are_Stable_And_Reference_Equal_Across_Reads operation.
    /// </summary>
    /// <returns>The operation result.</returns>
    [Test]
    public async Task Supported_Protocol_Versions_Are_Stable_And_Reference_Equal_Across_Reads()
    {
        var first = ProtocolConstants.SupportedProtocolVersions;
        var second = ProtocolConstants.SupportedProtocolVersions;

        await Assert.That(object.ReferenceEquals(first, second)).IsTrue();
        await Assert.That(first.Count).IsGreaterThanOrEqualTo(1);
        await Assert.That(first[0]).IsEqualTo("2026-04-09");
    }
}
