// Copyright (c) 2022-2026 Chris Pulman. All rights reserved.
// Chris Pulman licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using ReactiveMemory.MCP.Core.Models;
using ReactiveMemory.MCP.Core.Services;

namespace ReactiveMemory.MCP.Core.Tools;

/// <summary>Tool-shaped façade used by tests and the MCP server layer.</summary>
public static partial class ReactiveMemoryTools
{
    /// <summary>Documents the ClassifyMemoryAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "content">The content value.</param>
    public static Task<MemoryClassificationResult> ClassifyMemoryAsync(
        ReactiveMemoryService service,
        string content)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.ClassifyMemoryAsync(content);
    }

    /// <summary>Documents the ShouldStoreMemoryAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "content">The content value.</param>
    public static Task<ShouldStoreMemoryResult> ShouldStoreMemoryAsync(
        ReactiveMemoryService service,
        string content)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.ShouldStoreMemoryAsync(content);
    }

    /// <summary>Runs add memory with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="content">The content value.</param>
    /// <returns>The operation result.</returns>
    public static Task<AutoManageMemoryResult> AddMemoryAsync(
            ReactiveMemoryService service,
            string content) =>
            AddMemoryAsync(
            service,
            content,
            null,
            null,
            null);

    /// <summary>Runs add memory with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="content">The content value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <returns>The operation result.</returns>
    public static Task<AutoManageMemoryResult> AddMemoryAsync(
            ReactiveMemoryService service,
            string content,
            string? agentName) =>
            AddMemoryAsync(
            service,
            content,
            agentName,
            null,
            null);

    /// <summary>Runs add memory with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="content">The content value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <param name="sector">The sector value.</param>
    /// <returns>The operation result.</returns>
    public static Task<AutoManageMemoryResult> AddMemoryAsync(
            ReactiveMemoryService service,
            string content,
            string? agentName,
            string? sector) =>
            AddMemoryAsync(
            service,
            content,
            agentName,
            sector,
            null);

    /// <summary>Documents the AddMemoryAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "content">The content value.</param>
    /// <param name = "agentName">The agentName value.</param>
    /// <param name = "sector">The sector value.</param>
    /// <param name = "vault">The vault value.</param>
    public static Task<AutoManageMemoryResult> AddMemoryAsync(
        ReactiveMemoryService service,
        string content,
        string? agentName,
        string? sector,
        string? vault)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.AddMemoryAsync(content, agentName, sector, vault);
    }

    /// <summary>Runs get relevant memory with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="query">The query value.</param>
    /// <returns>The operation result.</returns>
    public static Task<SearchResult> GetRelevantMemoryAsync(
            ReactiveMemoryService service,
            string query) =>
            GetRelevantMemoryAsync(
            service,
            query,
            DefaultSearchLimit,
            null);

    /// <summary>Runs get relevant memory with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="query">The query value.</param>
    /// <param name="limit">The limit value.</param>
    /// <returns>The operation result.</returns>
    public static Task<SearchResult> GetRelevantMemoryAsync(
            ReactiveMemoryService service,
            string query,
            int limit) =>
            GetRelevantMemoryAsync(
            service,
            query,
            limit,
            null);

    /// <summary>Documents the GetRelevantMemoryAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "query">The query value.</param>
    /// <param name = "limit">The limit value.</param>
    /// <param name = "category">The category value.</param>
    public static Task<SearchResult> GetRelevantMemoryAsync(
        ReactiveMemoryService service,
        string query,
        int limit,
        MemoryClassificationCategory? category)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.GetRelevantMemoryAsync(query, limit, category);
    }

    /// <summary>Runs summarise memories with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="memories">The memories value.</param>
    /// <returns>The operation result.</returns>
    public static Task<MemorySummaryResult> SummariseMemoriesAsync(
            ReactiveMemoryService service,
            IEnumerable<string> memories) =>
            SummariseMemoriesAsync(
            service,
            memories,
            null);

    /// <summary>Documents the SummariseMemoriesAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "memories">The memories value.</param>
    /// <param name = "category">The category value.</param>
    public static Task<MemorySummaryResult> SummariseMemoriesAsync(
        ReactiveMemoryService service,
        IEnumerable<string> memories,
        MemoryClassificationCategory? category)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.SummariseMemoriesAsync(memories, category);
    }

    /// <summary>Runs prune memory with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <returns>The operation result.</returns>
    public static Task<MemoryPruneResult> PruneMemoryAsync(ReactiveMemoryService service) =>
            PruneMemoryAsync(
            service,
            false,
            DefaultPruneThreshold);

    /// <summary>Runs prune memory with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="apply">The apply value.</param>
    /// <returns>The operation result.</returns>
    public static Task<MemoryPruneResult> PruneMemoryAsync(
            ReactiveMemoryService service,
            bool apply) =>
            PruneMemoryAsync(
            service,
            apply,
            DefaultPruneThreshold);

    /// <summary>Documents the PruneMemoryAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "apply">The apply value.</param>
    /// <param name = "duplicateThreshold">The duplicateThreshold value.</param>
    public static Task<MemoryPruneResult> PruneMemoryAsync(
        ReactiveMemoryService service,
        bool apply,
        double duplicateThreshold)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.PruneMemoryAsync(apply, duplicateThreshold);
    }

    /// <summary>Runs auto manage memory with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="content">The content value.</param>
    /// <returns>The operation result.</returns>
    public static Task<AutoManageMemoryResult> AutoManageMemoryAsync(
            ReactiveMemoryService service,
            string content) =>
            AutoManageMemoryAsync(
            service,
            content,
            null,
            null,
            null,
            true,
            true);

    /// <summary>Runs auto manage memory with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="content">The content value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <returns>The operation result.</returns>
    public static Task<AutoManageMemoryResult> AutoManageMemoryAsync(
            ReactiveMemoryService service,
            string content,
            string? agentName) =>
            AutoManageMemoryAsync(
            service,
            content,
            agentName,
            null,
            null,
            true,
            true);

    /// <summary>Runs auto manage memory with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="content">The content value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <param name="sector">The sector value.</param>
    /// <returns>The operation result.</returns>
    public static Task<AutoManageMemoryResult> AutoManageMemoryAsync(
            ReactiveMemoryService service,
            string content,
            string? agentName,
            string? sector) =>
            AutoManageMemoryAsync(
            service,
            content,
            agentName,
            sector,
            null,
            true,
            true);

    /// <summary>Runs auto manage memory with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="content">The content value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <returns>The operation result.</returns>
    public static Task<AutoManageMemoryResult> AutoManageMemoryAsync(
            ReactiveMemoryService service,
            string content,
            string? agentName,
            string? sector,
            string? vault) =>
            AutoManageMemoryAsync(
            service,
            content,
            agentName,
            sector,
            vault,
            true,
            true);

    /// <summary>Runs auto manage memory with the default options.</summary>
    /// <param name="service">The service value.</param>
    /// <param name="content">The content value.</param>
    /// <param name="agentName">The agent name value.</param>
    /// <param name="sector">The sector value.</param>
    /// <param name="vault">The vault value.</param>
    /// <param name="summariseIfLarge">The summarise if large value.</param>
    /// <returns>The operation result.</returns>
    public static Task<AutoManageMemoryResult> AutoManageMemoryAsync(
            ReactiveMemoryService service,
            string content,
            string? agentName,
            string? sector,
            string? vault,
            bool summariseIfLarge) =>
            AutoManageMemoryAsync(
            service,
            content,
            agentName,
            sector,
            vault,
            summariseIfLarge,
            true);

    /// <summary>Documents the AutoManageMemoryAsync member.</summary>
    /// <returns>The operation result.</returns>
    /// <param name = "service">The service value.</param>
    /// <param name = "content">The content value.</param>
    /// <param name = "agentName">The agentName value.</param>
    /// <param name = "sector">The sector value.</param>
    /// <param name = "vault">The vault value.</param>
    /// <param name = "summariseIfLarge">The summariseIfLarge value.</param>
    /// <param name = "prune">The prune value.</param>
    public static Task<AutoManageMemoryResult> AutoManageMemoryAsync(
        ReactiveMemoryService service,
        string content,
        string? agentName,
        string? sector,
        string? vault,
        bool summariseIfLarge,
        bool prune)
    {
        ArgumentNullException.ThrowIfNull(service);
        return service.AutoManageMemoryAsync(content, agentName, sector, vault, summariseIfLarge, prune);
    }
}
